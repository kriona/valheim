using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// What a city's Chef, Baker and Brewer deliver at the end of their work, and whenever the chest one is delivered
	/// from fills (see CITIES.md's Jobs) - the Chef the onion soup and the cooked lox and deer meat, the Baker the bread
	/// and cloudberries and the Brewer the medium stamina and healing meads - from their own building's chests to
	/// the barracks' and taverns' food chests and every house's misc chest, 3 days of it for those who live there. The
	/// Chef and Baker leave out their own house, where their food is already kept, and the Baker keeps back the
	/// cloudberries for their lox meat pies (see KeptBack). The Jarl carries the Chef's and Baker's food on short trips in
	/// their idle time (see ShortTrip). A harbor's Chef delivers its cooked fish, seeker meat and hare meat, and its Baker
	/// nothing
	/// </summary>
	internal static class CityDeliveries
	{
		/// <summary>
		/// How many days of food and mead each place is stocked with
		/// </summary>
		internal const float Days = 3f;

		/// <summary>
		/// How many of each mead a viking is stocked with for a day
		/// </summary>
		internal const int MeadPerDay = 1;

		/// <summary>
		/// How many days of meals each place is stocked with for those on the PC vikings' diet while the city is low on
		/// food, with its backup food (see BackupTarget)
		/// </summary>
		internal const float BackupDays = 1f;

		/// <summary>
		/// How long before the end of its work a deliverer delivers, in hours
		/// </summary>
		internal const float Window = 1.5f;

		/// <summary>
		/// The deliverers the Maintenance Worker delivers for, the cook furthest behind on their orders first (see
		/// CityWorkOrders.MostBehind)
		/// </summary>
		internal static readonly CityProfessions.Profession[] Helped =
		{
			CityProfessions.Profession.Chef,
			CityProfessions.Profession.Baker
		};

		/// <summary>
		/// Checks whether a viking delivers for the cooks now (see Helped) - the Maintenance Worker, or a viking who took
		/// it up for the day, in its work time
		/// </summary>
		/// <param name="profession">The viking's profession</param>
		/// <param name="dayProfession">The profession it took up for the day, or None</param>
		/// <param name="activity">What its schedule has it doing now</param>
		/// <returns>True when it does</returns>
		internal static bool IsHelper(CityProfessions.Profession profession, CityProfessions.Profession dayProfession, CitySchedule.Activity activity)
		{
			return(activity == CitySchedule.Activity.Work && (profession == CityProfessions.Profession.MaintenanceWorker || dayProfession == CityProfessions.Profession.MaintenanceWorker));
		}

		/// <summary>
		/// Checks whether a cook hands all their deliveries over to the Maintenance Worker while the city has one, a filled
		/// chest they're delivered from included, so they keep cooking - the Chef does
		/// </summary>
		/// <param name="profession">The cook's profession</param>
		/// <returns>True when they do</returns>
		internal static bool HandsOver(CityProfessions.Profession profession)
		{
			return(profession == CityProfessions.Profession.Chef);
		}

		/// <summary>
		/// How many of a cook's foods the households are short of between them before a helper delivers for the cook ahead
		/// of loot and repairs (see ComesFirst), which is about half a day of the Chef's
		/// </summary>
		internal const int FirstShort = 100;

		/// <summary>
		/// How long after a helper picks a trip ahead of loot and repairs before it may pick another that way, in seconds,
		/// so the loot and repairs get their turn too
		/// </summary>
		internal const float FirstRest = 300f;

		/// <summary>
		/// Checks whether a helper looks for a cook's deliveries ahead of loot and repairs - while a household is out of
		/// one of their foods, or once the households are short of FirstShort of them, for a cook who hands all their
		/// deliveries over or in the last Window hours of the helper's work. What goes out is still up to Due
		/// </summary>
		/// <param name="orders">The city's orders</param>
		/// <param name="cook">The cook's profession</param>
		/// <param name="window">Whether the helper is in the last Window hours of its work</param>
		/// <returns>True when it does</returns>
		internal static bool ComesFirst(List<CityWorkOrders.Order> orders, CityProfessions.Profession cook, bool window)
		{
			int shortBy = 0;
			foreach (CityWorkOrders.Order order in orders)
			{
				if (order.Kind != CityWorkOrders.Kind.Deliver || order.Profession != cook)
				{
					continue;
				}
				if (order.Urgent)
				{
					return(true);
				}
				shortBy += order.Amount;
			}
			return((HandsOver(cook) || window) && shortBy >= FirstShort);
		}

		/// <summary>
		/// Checks whether an item a deliverer delivers is due to go out - once the chest it's delivered from has filled,
		/// so the deliverer's making goes on, and in the last Window hours of its work or while a household is out of it,
		/// unless a cook leaves those to a helper (see IsHelper), and the filled chest too when it hands them all over
		/// </summary>
		/// <param name="window">Whether the deliverer is in the last Window hours of its work</param>
		/// <param name="outOfIt">Whether a household is out of it (an urgent Deliver order)</param>
		/// <param name="sourceFilled">Whether the chest it's delivered from has filled</param>
		/// <param name="leftToHelpers">Whether a cook leaves its deliveries to a helper</param>
		/// <param name="handsOver">Whether the cook they're for hands all of them over (see HandsOver)</param>
		/// <returns>True when it's due</returns>
		internal static bool Due(bool window, bool outOfIt, bool sourceFilled, bool leftToHelpers, bool handsOver)
		{
			if (leftToHelpers)
			{
				return(sourceFilled && !handsOver);
			}
			return(sourceFilled || window || outOfIt);
		}

		/// <summary>
		/// Checks whether an item goes on a delivery trip - one that's due, or once anything on the trip is due, one the
		/// households are short of (an open Deliver order), so one trip serves each chest for all of it
		/// </summary>
		/// <param name="due">Whether the item is due to go out (see Due)</param>
		/// <param name="anyDue">Whether any item the deliverer delivers is due</param>
		/// <param name="orderOpen">Whether the city's Deliver order for the item is open</param>
		/// <returns>True when it goes</returns>
		internal static bool GoesAlong(bool due, bool anyDue, bool orderOpen)
		{
			return(due || (anyDue && orderOpen));
		}

		/// <summary>
		/// Lists the items whose Deliver orders a trip holds that it has no delivery of left, so it gives them back and
		/// another viking can carry them - once the trip is planned those that got no deliveries, and as it goes those
		/// whose last chest has had its delivery
		/// </summary>
		/// <param name="held">The items whose Deliver orders the trip holds, their prefabs</param>
		/// <param name="dropItems">The item of each delivery the trip has left</param>
		/// <returns>The items, in the order they're held</returns>
		internal static List<string> Delivered(List<string> held, List<string> dropItems)
		{
			return(held.FindAll((string item) => !dropItems.Contains(item)));
		}

		/// <summary>
		/// The most buildings a city's Jarl delivers food to on one trip in their idle time (see ShortTrip), so they're
		/// soon back to their own work
		/// </summary>
		internal const int JarlPlaces = 3;

		/// <summary>
		/// How long before the end of their work a city's Jarl starts their last trip, in hours, which leaves time for its
		/// JarlPlaces buildings
		/// </summary>
		internal const float JarlLastStart = 1.5f;

		/// <summary>
		/// How short of food a building is, for picking where a short trip goes (see ShortTrip)
		/// </summary>
		internal struct PlaceNeed
		{
			/// <summary>
			/// The smallest share the building holds of what it's stocked with, of the foods it's short of - 0 when it's
			/// out of one
			/// </summary>
			public float Left;

			/// <summary>
			/// How many of the foods it's short of and has room for, all together
			/// </summary>
			public int Short;
		}

		/// <summary>
		/// Picks the buildings a short trip goes to - those out of a food first, then those with the smallest share of one
		/// left, and of those alike the one short of the most, then the one given first
		/// </summary>
		/// <param name="needs">How short each building is, the nearest first</param>
		/// <param name="most">The most buildings the trip goes to</param>
		/// <returns>The buildings' indexes, the one most in need first, leaving out those short of nothing</returns>
		internal static List<int> ShortTrip(List<PlaceNeed> needs, int most)
		{
			List<int> places = new List<int>();
			for (int i = 0; i < needs.Count; i++)
			{
				if (needs[i].Short > 0)
				{
					places.Add(i);
				}
			}
			places.Sort((int a, int b) =>
			{
				int order = needs[a].Left.CompareTo(needs[b].Left);
				if (order == 0)
				{
					order = needs[b].Short.CompareTo(needs[a].Short);
				}
				return((order != 0) ? order : a.CompareTo(b));
			});
			if (places.Count > most)
			{
				places.RemoveRange(most, places.Count - most);
			}
			return(places);
		}

		/// <summary>
		/// Finds the stop a trip goes to next - the nearest one left, so it walks from each to the one nearest it
		/// </summary>
		/// <param name="from">Where the deliverer is</param>
		/// <param name="stops">Where each stop is, or null for one it has nothing for</param>
		/// <returns>The stop's index, the first of those as near, or -1 when there's none</returns>
		internal static int NearestStop(Vector3 from, List<Vector3?> stops)
		{
			int nearest = -1;
			float nearestDistance = float.MaxValue;
			for (int i = 0; i < stops.Count; i++)
			{
				if (!stops[i].HasValue)
				{
					continue;
				}
				float distance = Vector3.Distance(stops[i].Value, from);
				if (distance < nearestDistance)
				{
					nearest = i;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Each delivered food and mead's chest it's delivered from, by its role's name (see CityChests.RoleName), those
		/// of every kind of city. Which of them go out in each goes by Delivers
		/// </summary>
		internal static readonly Dictionary<string, string> Sources = new Dictionary<string, string>
		{
			{ "OnionSoup", "Cookhouse:1" },
			{ "CookedLoxMeat", "Cookhouse:4" },
			{ CityFood.CookedDeerMeat, "Cookhouse:2" },
			{ CityFood.CookedFish, "Cookhouse:1" },
			{ CityFood.CookedSeekerMeat, "Cookhouse:4" },
			{ CityFood.CookedHareMeat, "Cookhouse:2" },
			{ CityFood.CookedAsksvin, "Cookhouse:4" },
			{ CityFood.CookedVolture, "Cookhouse:2" },
			{ CityFood.CookedMoose, "Cookhouse:4" },
			{ CityFood.MeatInBread, "Cookhouse:1" },
			{ CityFood.CookedBlubber, "Bakery:3" },
			{ "Bread", "Bakery:3" },
			{ CityFood.Cloudberry, "Bakery:0" },
			{ CityBrewing.StaminaMead, "Brewery:3" },
			{ CityBrewing.HealingMead, "Brewery:3" },
			{ CityBrewing.HarborHealingMead, "Brewery:3" }
		};

		/// <summary>
		/// The chest of each item the city makes but delivers to no chest, by its role's name - the poison resistance mead,
		/// which the Vikings going on a quest take from the Brewery, the feasts, which are set out on tables, and the lox
		/// meat pies they're made from, in a harbor the Misthare Supreme or in an Ashlands city the Scorching Medleys, and
		/// the mages' eitr food, which each mage takes from there (see CityMageFood). The feasts' porridge goes in their own
		/// chest first (see CityFeasts.ShortOf). A chest has no room for the other kinds of city's (see CityChests.OwnRoles)
		/// </summary>
		private static readonly Dictionary<string, string> Undelivered = new Dictionary<string, string>
		{
			{ CityFeasts.Item, CityFeasts.Chest },
			{ CityFood.LoxPie, CityFeasts.Chest },
			{ CityFeasts.MistlandsItem, CityFeasts.Chest },
			{ CityFood.MisthareSupreme, CityFeasts.Chest },
			{ CityFood.Porridge, CityMageFood.Chest },
			{ CityFood.SeekerAspic, CityMageFood.Chest },
			{ CityFeasts.AshlandsItem, CityFeasts.Chest },
			{ CityFood.ScorchingMedley, CityFeasts.Chest },
			{ CityFood.BerryBroth, CityMageFood.Chest },
			{ CityFood.MarinatedGreens, CityMageFood.Chest },
			{ CityFeasts.DeepNorthItem, CityFeasts.Chest },
			{ CityFood.Meatballs, CityMageFood.Chest },
			{ CityFood.OvenPancake, CityMageFood.Chest },
			{ CityBrewing.PoisonMead, "Brewery:3" }
		};

		/// <summary>
		/// Finds the chest a food or mead the city makes is put in, whether it's delivered from there (see Sources) or
		/// kept there (see Undelivered)
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <returns>The chest's role's name, or null for anything the city doesn't make</returns>
		internal static string MadeInto(string item)
		{
			if (Sources.TryGetValue(item, out string role) || Undelivered.TryGetValue(item, out role))
			{
				return(role);
			}
			return(null);
		}

		/// <summary>
		/// The chests food and mead are delivered to, by their roles' names - the barracks' 5 food chests holding its 3
		/// days between them
		/// </summary>
		internal static readonly string[] Destinations =
		{
			CityDesigns.BarracksName + ":3",
			CityDesigns.BarracksName + ":4",
			CityDesigns.BarracksName + ":5",
			CityDesigns.BarracksName + ":6",
			CityDesigns.BarracksName + ":7",
			CityDesigns.TavernName + ":0",
			"Jarl:0",
			"Bakery:5",
			"Cookhouse:6",
			"Brewery:5",
			CityHomes.SmithName + ":4",
			"Shop:5",
			CityHomes.WeaverName + ":5"
		};

		/// <summary>
		/// Lists what a profession delivers - past the Plains, the Chef the city's own meals, the Baker nothing but a Deep
		/// North city's cooked seal blubber, and the Brewer major healing mead in place of medium
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>The items' prefabs, none for a profession that delivers nothing</returns>
		internal static string[] Delivers(CityProfessions.Profession profession, CityKind city = null)
		{
			bool plains = ((city ?? CityKind.Plains) == CityKind.Plains);
			switch (profession)
			{
				case CityProfessions.Profession.Chef:
					if (city == CityKind.Ashlands)
					{
						return(new[] { CityFood.OnionSoup, CityFood.CookedAsksvin, CityFood.CookedVolture });
					}
					if (city == CityKind.DeepNorth)
					{
						return(new[] { CityFood.CookedMoose, CityFood.MeatInBread });
					}
					return((city == CityKind.Mistlands) ? new[] { CityFood.CookedFish, CityFood.CookedSeekerMeat, CityFood.CookedHareMeat } : new[] { "OnionSoup", "CookedLoxMeat", CityFood.CookedDeerMeat });
				case CityProfessions.Profession.Baker:
					if (city == CityKind.DeepNorth)
					{
						return(new[] { CityFood.CookedBlubber });
					}
					return(plains ? new[] { "Bread", CityFood.Cloudberry } : new string[0]);
				case CityProfessions.Profession.Brewer:
					return(new[] { CityBrewing.StaminaMead, (plains ? CityBrewing.HealingMead : CityBrewing.HarborHealingMead) });
			}
			return(new string[0]);
		}

		/// <summary>
		/// Checks whether an item a profession delivers goes out on the city's diet - all of them but the cooked deer meat
		/// on the feast diet, which stays in the pantry as the city's stockpile (see CityFood.DeerMeatKept)
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="diet">The city's diet</param>
		/// <returns>True when it does</returns>
		internal static bool GoesOut(string item, CityFood.Diet diet)
		{
			return(item != CityFood.CookedDeerMeat || !CityFood.OnFeasts(diet));
		}

		/// <summary>
		/// What a shopkeeper fetches from the farm for what it makes - an item, the chest it goes in and the chests it's
		/// fetched from, by their roles' names
		/// </summary>
		internal struct Fetch
		{
			public string Item;
			public string To;
			public string[] From;
		}

		/// <summary>
		/// Lists what a profession fetches from the farm (see PLAINS_CITIES.md's Chef) - the Chef and the Maintenance Worker the
		/// onions and lox meat from the Farmhouse, until the Cookhouse's chests of them are full. Only a Plains city has
		/// farms to fetch from
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="city">The kind of city (see CityKind.BaseOf), or null for a Plains city</param>
		/// <returns>What it fetches, none for a profession that fetches nothing</returns>
		internal static Fetch[] Fetches(CityProfessions.Profession profession, CityKind city = null)
		{
			if ((city ?? CityKind.Plains) != CityKind.Plains || (profession != CityProfessions.Profession.Chef && profession != CityProfessions.Profession.MaintenanceWorker))
			{
				return(new Fetch[0]);
			}
			string farmhouse = CityDesigns.FarmhouseName + ":";
			return(new[]
			{
				new Fetch { Item = "Onion", To = "Cookhouse:0", From = new[] { farmhouse + "0", farmhouse + "1" } },
				new Fetch { Item = "LoxMeat", To = "Cookhouse:3", From = new[] { farmhouse + "9" } }
			});
		}

		/// <summary>
		/// Gets how many of an item the chest it's delivered from keeps back from deliveries, by the city's ledger (see
		/// CityLedger.HeldBack) - the cloudberries the Baker bakes their lox meat pies with, the food the
		/// city stockpiles (see CityFood.DeerMeatKept and SharedStockKept), and none of anything else.
		/// Before the city is counted, it's what the ledger would hold (see CityChests.BakeryCloudberries)
		/// </summary>
		/// <param name="ledger">The city's ledger, or null before it's counted</param>
		/// <param name="item">The item's prefab</param>
		/// <returns>How many</returns>
		internal static int KeptBack(CityLedger ledger, string item)
		{
			if (ledger == null)
			{
				return((item == CityFood.Cloudberry) ? CityChests.BakeryCloudberries : 0);
			}
			return(CityLedger.Get(ledger.HeldBack, item));
		}

		/// <summary>
		/// Works out how many of a delivered item a chest can spare for making something else, like the Brewer's mead
		/// bases - in the chest it's delivered from, what it holds past what's left there, none in a chest it's delivered
		/// to, whose items are the households', and all of it in any other
		/// </summary>
		/// <param name="role">The chest's role's name, or null for a chest with none</param>
		/// <param name="item">The item's prefab</param>
		/// <param name="held">How many of it the chest holds</param>
		/// <param name="left">How many of it are left in the chest it's delivered from</param>
		/// <returns>How many</returns>
		internal static int Spare(string role, string item, int held, int left)
		{
			if (role != null && Sources.TryGetValue(item, out string source) && role == source)
			{
				return(Mathf.Max(0, held - left));
			}
			return(IsDestination(role) ? 0 : held);
		}

		/// <summary>
		/// Checks whether a chest is one food and mead are delivered to (see Destinations)
		/// </summary>
		/// <param name="role">The chest's role's name, or null for a chest with none</param>
		/// <returns>True when it is</returns>
		internal static bool IsDestination(string role)
		{
			return(role != null && System.Array.IndexOf(Destinations, role) >= 0);
		}

		/// <summary>
		/// Checks whether a chest takes an item a viking puts away only once the chest it's delivered from has no room
		/// for it - a place a food is delivered to, for that food - so what's brought home, like the Foragers'
		/// cloudberries, goes to the shop that delivers it
		/// </summary>
		/// <param name="role">The chest's role's name, or null for a chest with none</param>
		/// <param name="item">The item's prefab, or null</param>
		/// <returns>True when it does</returns>
		internal static bool TakesAfterSource(string role, string item)
		{
			return(item != null && Sources.ContainsKey(item) && IsDestination(role));
		}

		/// <summary>
		/// Checks whether a profession delivers to a chest - one of the destinations, but for the Chef's and Baker's own
		/// house's
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <param name="role">The chest's role's name</param>
		/// <returns>True when it does</returns>
		internal static bool DeliversTo(CityProfessions.Profession profession, string role)
		{
			if (!IsDestination(role))
			{
				return(false);
			}
			string own = CityHomes.DesignFor(profession, true);
			return(profession == CityProfessions.Profession.Brewer || !role.StartsWith(own + ":", System.StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Works out how many of an item a place is stocked with for those who live there - 3 days of a food for those
		/// whose diet has it, each eating it again once it's 60% worn off, or 3 days of a mead for everyone
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="pcs">How many on the PC vikings' diet live there (see CityFood.OnNPCDiet)</param>
		/// <param name="npcs">How many on the NPC vikings' diet live there</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="burnTime">How long the food lasts, in seconds, or 0 for a mead</param>
		/// <param name="diet">The city's diet</param>
		/// <param name="dvergr">How many PC and NPC Dvergr live there, who get mead but no food</param>
		/// <returns>How many</returns>
		internal static int Target(string item, int pcs, int npcs, float dayLength, float burnTime, CityFood.Diet diet, int dvergr = 0)
		{
			if (!CityFood.DietFood(item))
			{
				return(Mathf.CeilToInt(Days * MeadPerDay * (pcs + npcs + dvergr)));
			}
			return(CityFood.Eaten(item, Days, pcs, npcs, dayLength, burnTime, diet));
		}

		/// <summary>
		/// Checks whether a trip carries the city's backup food along (see CityFood.BackupFood) - the Chef's, whose
		/// Cookhouse keeps it in its pantry, by the Chef or a helper, while the city is low on food. The Chef leaves it to
		/// a helper at work, as the Chef's own food is
		/// </summary>
		/// <param name="profession">The profession whose food goes out</param>
		/// <param name="helping">Whether a helper makes the trip for them (see VillageLife.FindDeliveryHelpWork)</param>
		/// <param name="leftToHelpers">Whether the Chef leaves the deliveries to a helper at work</param>
		/// <param name="low">Whether the city is low on food</param>
		/// <returns>True when it does</returns>
		internal static bool CarriesBackup(CityProfessions.Profession profession, bool helping, bool leftToHelpers, bool low)
		{
			return(low && profession == CityProfessions.Profession.Chef && (helping || !leftToHelpers));
		}

		/// <summary>
		/// Works out how much food a place gets for those on the PC vikings' diet who live there while the city is low
		/// on food - BackupDays of their meals, counting the city's meals and its backup food alike
		/// </summary>
		/// <param name="pcs">How many on the PC vikings' diet live there (see CityFood.OnNPCDiet)</param>
		/// <param name="mealsPerDay">How many meals one of them eats in a day (see CityFood.MealsPerDay)</param>
		/// <returns>How many</returns>
		internal static int BackupTarget(int pcs, float mealsPerDay)
		{
			return(Mathf.CeilToInt(BackupDays * pcs * mealsPerDay));
		}

		/// <summary>
		/// Shares the backup food a trip can take among the places short of it - each place all it's short of when
		/// there's enough, and otherwise its share by how short it is, the food left over by rounding down going to the
		/// places shortest of it first, the earliest of those alike
		/// </summary>
		/// <param name="needs">How much food each place is short of</param>
		/// <param name="available">How much backup food there is</param>
		/// <returns>How much goes to each place</returns>
		internal static int[] BackupShares(int[] needs, int available)
		{
			int[] shares = new int[needs.Length];
			int total = 0;
			foreach (int need in needs)
			{
				total += Mathf.Max(0, need);
			}
			if (total <= available)
			{
				for (int i = 0; i < needs.Length; i++)
				{
					shares[i] = Mathf.Max(0, needs[i]);
				}
				return(shares);
			}
			int given = 0;
			for (int i = 0; i < needs.Length; i++)
			{
				shares[i] = (int)((long)Mathf.Max(0, needs[i]) * Mathf.Max(0, available) / total);
				given += shares[i];
			}
			List<int> order = new List<int>();
			for (int i = 0; i < needs.Length; i++)
			{
				order.Add(i);
			}
			order.Sort((int a, int b) => ((needs[a] != needs[b]) ? needs[b].CompareTo(needs[a]) : a.CompareTo(b)));
			for (int i = 0; given < available && i < order.Count; i++)
			{
				if (needs[order[i]] > shares[order[i]])
				{
					shares[order[i]]++;
					given++;
				}
			}
			return(shares);
		}
	}
}
