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
		/// What an order asks for - making a food or mead, delivering an item to the households, fetching an item from the
		/// farm, stocking a chest that keeps a set count of an item, and planting the fields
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
		/// The professions that make what's delivered to the households - the city's food and its meads
		/// </summary>
		internal static readonly CityProfessions.Profession[] Makers =
		{
			CityProfessions.Profession.Chef,
			CityProfessions.Profession.Baker,
			CityProfessions.Profession.Brewer
		};

		/// <summary>
		/// Lists what a profession makes for the households - the Chef's and Baker's foods in any kind of city (see
		/// CityFood.MakesAnywhere) and the Brewer's meads (see CityBrewing.Meads), as a city's ledger has room only for its
		/// own
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>The items' prefab names, none for a profession that makes none of them</returns>
		internal static string[] Makes(CityProfessions.Profession profession)
		{
			return((profession == CityProfessions.Profession.Brewer) ? CityBrewing.Meads : CityFood.MakesAnywhere(profession));
		}

		/// <summary>
		/// Lists what a profession makes for the households in one kind of city - the Chef's and Baker's foods there (see
		/// CityFood.Makes), and the Brewer's meads (see CityBrewing.MadeIn)
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="harbor">Whether its city is a harbor</param>
		/// <returns>The items' prefab names, none for a profession that makes none of them</returns>
		internal static string[] Makes(CityProfessions.Profession profession, bool harbor)
		{
			return((profession == CityProfessions.Profession.Brewer) ? CityBrewing.MadeIn(harbor) : CityFood.Makes(profession, harbor));
		}

		/// <summary>
		/// Checks whether an item is one a Make order can be for (see Makes)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it is</returns>
		internal static bool Made(string item)
		{
			foreach (CityProfessions.Profession maker in Makers)
			{
				if (System.Array.IndexOf(Makes(maker), item) >= 0)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Works out how many meals a city's Merchant buys from players in their shop, or goes for at another village (see
		/// CityFoodTrips) - while its food is low, as many as bring it back to CityFood.LowDays of them, less those on
		/// their way home
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <returns>How many, or 0 while its food is enough or hasn't been counted</returns>
		internal static int MealsToBuy(CityLedger ledger)
		{
			if (!ledger.FoodCounted || ledger.Food == CityFood.Level.Enough || ledger.FoodCount.PerDay <= 0f)
			{
				return(0);
			}
			return(MealsShort(ledger, CityFood.LowDays));
		}

		/// <summary>
		/// Works out how many meals a city lacks for a number of days, less those on their way home
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <param name="days">The days</param>
		/// <returns>How many, or int.MaxValue while its food hasn't been counted against its vikings</returns>
		internal static int MealsShort(CityLedger ledger, float days)
		{
			if (!ledger.FoodCounted || ledger.FoodCount.PerDay <= 0f)
			{
				return(int.MaxValue);
			}
			int onTheWay = 0;
			foreach (KeyValuePair<string, int> item in ledger.OnTheWay)
			{
				onTheWay += (CityFood.CityMeal(item.Key, ledger.Diet) ? item.Value : 0);
			}
			int wanted = (int)System.Math.Ceiling(days * ledger.FoodCount.PerDay);
			return(System.Math.Max(0, wanted - ledger.FoodCount.Food - onTheWay));
		}

		/// <summary>
		/// Works out how many of an item a Make order asks for - what its chest has room for less what's on the way and
		/// what the unbaked food, or for a mead its bases and the fermenters, turn into, so the Chef, Baker and Brewer
		/// stock their chests until they're full however many days of meals and mead the city has, and no further
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <param name="made">The item's prefab name</param>
		/// <param name="room">How many more of it its chest takes</param>
		/// <returns>How many</returns>
		internal static int MakeAmount(CityLedger ledger, string made, int room)
		{
			return(room - Arriving(ledger, made) - CityLedger.Get(ledger.Brewing, made));
		}

		/// <summary>
		/// Counts how many of an item are made already and on their way to its chest - brought home by quests, on the
		/// cooking stations, carried to be put away or lying about the city
		/// </summary>
		/// <param name="ledger">The city's ledger</param>
		/// <param name="made">The item's prefab name</param>
		/// <returns>How many</returns>
		private static int Arriving(CityLedger ledger, string made)
		{
			return(CityLedger.Get(ledger.OnTheWay, made) + CityLedger.Get(ledger.Coming, made));
		}

		/// <summary>
		/// Works out how many more of an item its chest takes once those already made are in it (see Arriving) - by the
		/// lesser of its room now and as the ledger counted it, so what was just put in it is never missed
		/// </summary>
		/// <param name="ledger">The city's ledger, or null before it's counted</param>
		/// <param name="made">The item's prefab name</param>
		/// <param name="room">How many more of it its chest takes now, or int.MaxValue with no chest the viking may use</param>
		/// <returns>How many, or int.MaxValue when neither knows its room</returns>
		internal static int FillRoom(CityLedger ledger, string made, int room)
		{
			if (ledger != null && ledger.Room.TryGetValue(made, out int counted))
			{
				room = System.Math.Min(room, counted);
			}
			return((ledger == null || room == int.MaxValue) ? room : room - Arriving(ledger, made));
		}

		/// <summary>
		/// Works out a city's work orders from its ledger, the urgent first and otherwise in the order of Kind:
		/// - Make: each food the Chef and Baker make and mead the Brewer brews whose chest has room, less what's on the way
		///   and brewing (see MakeAmount), the foods urgent while food is low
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
			foreach (CityProfessions.Profession maker in Makers)
			{
				foreach (string made in Makes(maker))
				{
					if (ledger.Room.TryGetValue(made, out int room))
					{
						Add(orders, Kind.Make, made, MakeAmount(ledger, made, room), maker, (low && maker != CityProfessions.Profession.Brewer));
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
				if (System.Array.IndexOf(CityDeliveries.Delivers(profession), item) >= 0 || System.Array.IndexOf(CityDeliveries.Delivers(profession, true), item) >= 0)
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
		/// Works out how much of a profession's orders is undone - the amounts of all its open orders together: what it
		/// still has to make, deliver and fetch
		/// </summary>
		/// <param name="orders">The city's orders</param>
		/// <param name="profession">The profession</param>
		/// <returns>How much, 0 with none open</returns>
		internal static int Backlog(List<Order> orders, CityProfessions.Profession profession)
		{
			int total = 0;
			foreach (Order order in orders)
			{
				if (order.Profession == profession)
				{
					total += order.Amount;
				}
			}
			return(total);
		}

		/// <summary>
		/// Orders professions by how far behind they are on their orders (see Backlog), the furthest first - those as far
		/// behind as each other keeping the order they're given in
		/// </summary>
		/// <param name="orders">The city's orders</param>
		/// <param name="professions">The professions</param>
		/// <returns>The professions, the furthest behind first</returns>
		internal static CityProfessions.Profession[] MostBehind(List<Order> orders, CityProfessions.Profession[] professions)
		{
			CityProfessions.Profession[] sorted = (CityProfessions.Profession[])professions.Clone();
			int[] backlogs = new int[sorted.Length];
			for (int i = 0; i < sorted.Length; i++)
			{
				backlogs[i] = Backlog(orders, sorted[i]);
			}
			// An insertion sort, so professions as far behind keep their order
			for (int i = 1; i < sorted.Length; i++)
			{
				CityProfessions.Profession profession = sorted[i];
				int backlog = backlogs[i];
				int j = i - 1;
				while (j >= 0 && backlogs[j] < backlog)
				{
					sorted[j + 1] = sorted[j];
					backlogs[j + 1] = backlogs[j];
					j--;
				}
				sorted[j + 1] = profession;
				backlogs[j + 1] = backlog;
			}
			return(sorted);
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
		/// Checks whether a viking stays home from a quest for the city's orders - holding the claim on an order still
		/// open (see CityOrderClaims), or having taken up a profession for the day that has an urgent order open
		/// </summary>
		/// <param name="orders">The city's orders</param>
		/// <param name="claims">The claims on them</param>
		/// <param name="viking">The viking's ZDO</param>
		/// <param name="dayWork">The profession it took up for the day, or None</param>
		/// <param name="now">The world time, in ticks</param>
		/// <returns>True when it does</returns>
		internal static bool KeepsHome(List<Order> orders, List<CityOrderClaims.Claim> claims, ZDOID viking, CityProfessions.Profession dayWork, long now)
		{
			foreach (CityOrderClaims.Claim claim in claims)
			{
				if (claim.Viking == viking && claim.Until > now && orders.Exists((Order order) => order.Key() == claim.Key))
				{
					return(true);
				}
			}
			return(dayWork != CityProfessions.Profession.None && orders.Exists((Order order) => order.Profession == dayWork && order.Urgent));
		}

		/// <summary>
		/// Works out how many of an item a city's Chef, Baker or Brewer makes - what its chest has room for now, and once
		/// the ledger has counted that chest, no more than the item's Make order asks for, none with no order open
		/// </summary>
		/// <param name="ledger">The city's ledger, or null before it's counted</param>
		/// <param name="made">The item's prefab name</param>
		/// <param name="room">How many more of it its chest takes now, or int.MaxValue with no chest loaded</param>
		/// <returns>How many</returns>
		internal static int MakeRoom(CityLedger ledger, string made, int room)
		{
			if (ledger == null || !ledger.Room.ContainsKey(made))
			{
				return(room);
			}
			Order order = Find(ledger.Orders(), Kind.Make, made);
			return(System.Math.Min(room, (order != null) ? order.Amount : 0));
		}

		/// <summary>
		/// Works out how many more of a food a city's cook puts on its stations - what its chest has room for now, and once
		/// the ledger has counted that chest, no more than the room it counted less what's on the way (see Arriving). What's
		/// waiting to be baked doesn't count against it, as the Make order has it already and it's what goes on next
		/// </summary>
		/// <param name="ledger">The city's ledger, or null before it's counted</param>
		/// <param name="made">The food's prefab name</param>
		/// <param name="room">How many more of it its chest takes now, less what's on the stations and in the cook's hands,
		/// or int.MaxValue with no chest loaded</param>
		/// <returns>How many</returns>
		internal static int CookRoom(CityLedger ledger, string made, int room)
		{
			if (ledger == null || !ledger.Room.TryGetValue(made, out int counted))
			{
				return(room);
			}
			return(System.Math.Min(room, counted - Arriving(ledger, made)));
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
