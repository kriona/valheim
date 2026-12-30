using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Chef, Baker and Brewer delivering food and mead (see FindDeliveryWork)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far past a building's walls a chest still counts as in it, in meters
		/// </summary>
		private const float DeliveryHousePadding = 0.5f;

		/// <summary>
		/// How often a deliverer looks again for a delivery outside the delivery window when its last look found none,
		/// in seconds, since it goes through the city's chests
		/// </summary>
		private const float DeliveryLookInterval = 15f;

		/// <summary>
		/// When the viking next looks for a delivery outside the delivery window, by Time.time
		/// </summary>
		private float nextDeliveryLook;

		/// <summary>
		/// When the viking next looks for a delivery for a cook ahead of loot and repairs, by Time.time - apart from
		/// nextDeliveryLook, so finding none there doesn't put off the look after the repairs
		/// </summary>
		private float nextFirstDelivery;

		/// <summary>
		/// A chest a deliverer stops at - one it takes something from, or delivers something to - with the item and how
		/// many
		/// </summary>
		private struct DeliveryStop
		{
			public Container Chest;
			public string Item;
			public int Count;
		}

		/// <summary>
		/// Finds a delivery for a city's Chef, Baker or Brewer - everything they deliver in the last
		/// CityDeliveries.Window hours of their work, and at any time in their work what has filled the chest it's
		/// delivered from (see SourceFilled), so their making goes on, and what a household has none of (an urgent
		/// Deliver order, see CityWorkOrders). A Baker leaves the end of work and the households out of a food to the
		/// vikings who deliver for them while one is at work (see DeliveryHelper), and goes out only for a chest it's
		/// delivered from that has filled. A Chef leaves them all their deliveries, at any hour while the city has a
		/// Maintenance Worker (see CityDeliveries.HandsOver). One trip takes each item from the nearest chest
		/// it's kept in to every chest it's delivered to whose building's chests of it hold less than 3 days of it for
		/// those who live there (see HeldInBuilding), the nearest first - as much as each is short of and has room for,
		/// up to what the chests it's kept in hold past what they keep back (see CityDeliveries.KeptBack) and they can
		/// carry (see DeliveryTake)
		/// </summary>
		/// <returns>The job, or null when every place has its food and mead, or nothing is due to go out</returns>
		private Job FindDeliveryWork()
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			ZDO zdo = nview.GetZDO();
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			if (CityDeliveries.Delivers(profession).Length == 0)
			{
				return(null);
			}
			bool window = (CitySchedule.UntilPartEndNow(zdo) <= CityDeliveries.Window);
			if (!window && Time.time < nextDeliveryLook)
			{
				return(null);
			}
			bool leftToHelpers = (System.Array.IndexOf(CityDeliveries.Helped, profession) >= 0 && DeliveryHelper(CityDeliveries.HandsOver(profession)));
			if (leftToHelpers && Time.time < nextDeliveryLook)
			{
				return(null);
			}
			Job job = DeliveryFor(profession, false, window, leftToHelpers, UsableChests(), CityWorkOrders.Of(village));
			if (job == null && (!window || leftToHelpers))
			{
				nextDeliveryLook = Time.time + DeliveryLookInterval;
			}
			return(job);
		}

		/// <summary>
		/// Checks whether another of the city's vikings delivers for the cooks now (see CityDeliveries.IsHelper) - the
		/// Maintenance Worker, or a viking who took it up for the day, in its work time
		/// </summary>
		/// <param name="anyHour">True to count the city's own Maintenance Worker at any hour</param>
		/// <returns>True when one does</returns>
		private bool DeliveryHelper(bool anyHour)
		{
			if (EnvMan.instance == null)
			{
				return(false);
			}
			int day = EnvMan.instance.GetDay();
			foreach (Character viking in village.Vikings())
			{
				ZNetView view = viking.m_nview;
				if (viking == humanoid || view == null || !view.IsValid() || viking.IsDead())
				{
					continue;
				}
				ZDO zdo = view.GetZDO();
				if (anyHour && CityProfessions.Of(zdo) == CityProfessions.Profession.MaintenanceWorker)
				{
					return(true);
				}
				if (CitySchedule.Now(zdo, out CitySchedule.Activity activity) && CityDeliveries.IsHelper(CityProfessions.Of(zdo), CityDayWork.Of(zdo, day), activity))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// For the test log, the game hour a cook last counted leaving each item's delivery to a helper, by the item (see
		/// NoteDeliveryLeft)
		/// </summary>
		private readonly Dictionary<string, int> deliveryLeftHours = new Dictionary<string, int>();

		/// <summary>
		/// Counts, once a game hour for each item, a cook leaving an item due to go out to a helper (see DeliveryHelper)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="why">Why it's due, like "end of work"</param>
		private void NoteDeliveryLeft(string item, string why)
		{
			if ((!TestLog.On && !Player.m_debugMode) || EnvMan.instance == null)
			{
				return;
			}
			int hour = EnvMan.instance.GetDay() * 24 + Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * 24f);
			if (deliveryLeftHours.TryGetValue(item, out int last) && last == hour)
			{
				return;
			}
			deliveryLeftHours[item] = hour;
			TestLog.Count("Delivery hours a cook left to a helper, by item and why", item + ": " + why);
		}

		/// <summary>
		/// Finds a delivery for a city's Maintenance Worker, or any viking who takes on the deliveries with none of its
		/// own to make, to make for a cook (see CityDeliveries.Helped) - the cook furthest behind on their orders first
		/// (see CityWorkOrders.MostBehind) - in the last CityDeliveries.Window hours of its work, for a household out of a
		/// food (an urgent Deliver order), or for a cook who hands them all over, once a chest it's delivered from has
		/// filled (see CityDeliveries.HandsOver), the way the cook would make it (see DeliveryFor). The claims on the
		/// city's Deliver orders keep it and the cook from carrying the same food or mead at once
		/// </summary>
		/// <param name="firstOnly">True to find only a delivery that comes ahead of loot and repairs (see
		/// CityDeliveries.ComesFirst), at most one every CityDeliveries.FirstRest seconds</param>
		/// <returns>The job, or null when nothing is due to go out or every place has its food</returns>
		private Job FindDeliveryHelpWork(bool firstOnly)
		{
			if (village == null || !village.IsCity() || Time.time < (firstOnly ? nextFirstDelivery : nextDeliveryLook))
			{
				return(null);
			}
			ZDO zdo = nview.GetZDO();
			if (CityDeliveries.Delivers(CityProfessions.Of(zdo)).Length > 0)
			{
				return(null);
			}
			bool window = (CitySchedule.UntilPartEndNow(zdo) <= CityDeliveries.Window);
			List<CityWorkOrders.Order> orders = CityWorkOrders.Of(village);
			List<Container> chests = UsableChests();
			foreach (CityProfessions.Profession cook in CityWorkOrders.MostBehind(orders, CityDeliveries.Helped))
			{
				if (firstOnly && !CityDeliveries.ComesFirst(orders, cook, window))
				{
					continue;
				}
				if (!window && !CityDeliveries.HandsOver(cook) && !orders.Exists((CityWorkOrders.Order order) => order.Kind == CityWorkOrders.Kind.Deliver && order.Urgent && order.Profession == cook))
				{
					continue;
				}
				Job job = DeliveryFor(cook, true, window, false, chests, orders);
				if (job != null)
				{
					if (firstOnly)
					{
						nextFirstDelivery = Time.time + CityDeliveries.FirstRest;
						TestLog.Count("City", "Delivery trips made ahead of loot and repairs");
					}
					return(job);
				}
			}
			if (firstOnly)
			{
				nextFirstDelivery = Time.time + DeliveryLookInterval;
			}
			else
			{
				nextDeliveryLook = Time.time + DeliveryLookInterval;
			}
			return(null);
		}

		/// <summary>
		/// Plans a delivery trip of what a profession delivers (see FindDeliveryWork) - everything in the delivery
		/// window, what a household has none of, and what has filled the chest it's delivered from, which a helper sees to
		/// only for a cook who hands all their deliveries over (see CityDeliveries.Due and HandsOver), and once any of
		/// those goes, every other item it delivers that the households are short of (see CityDeliveries.GoesAlong). The
		/// trip leaves out the items whose city's Deliver order another viking holds, so one trip at a time carries each
		/// food or mead, and claims the orders of only those it plans deliveries of (see HoldDelivery), planning
		/// again without any it can't claim - a claim asked of another game and given back before it answers would hold the
		/// order until it ran out. While the city is low on food, a trip of the Chef's carries its backup food along too
		/// (see CityDeliveries.CarriesBackup and PlanBackupDeliveries), going out even when that's all it carries
		/// </summary>
		/// <param name="profession">The profession whose food and mead go out</param>
		/// <param name="helping">Whether the viking delivers for a viking of that profession (see FindDeliveryHelpWork)</param>
		/// <param name="window">Whether the viking is in the last CityDeliveries.Window hours of its work</param>
		/// <param name="leftToHelpers">Whether a cook leaves its deliveries to a helper (see DeliveryHelper)</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="orders">The city's orders</param>
		/// <returns>The job, or null when nothing is due to go out or every place has its food and mead</returns>
		private Job DeliveryFor(CityProfessions.Profession profession, bool helping, bool window, bool leftToHelpers, List<Container> chests, List<CityWorkOrders.Order> orders)
		{
			CityFood.Diet diet = CityFood.DietOf(village);
			string[] items = System.Array.FindAll(CityDeliveries.Delivers(profession, CityKind.IsHarbor(village)),(string item) => CityDeliveries.GoesOut(item, diet));
			bool handsOver = CityDeliveries.HandsOver(profession);
			bool[] due = new bool[items.Length];
			bool anyDue = false;
			bool urgent = false;
			for (int i = 0; i < items.Length; i++)
			{
				string item = items[i];
				CityWorkOrders.Order order = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Deliver, item);
				bool outOfIt = (order != null && order.Urgent);
				bool filled = false;
				if ((!helping || handsOver) && !CityDeliveries.Due(window, outOfIt, false, leftToHelpers, handsOver))
				{
					ItemDrop.ItemData sample = RoomSample(item);
					filled = (sample != null && SourceFilled(SourceRoom(item, chests), sample.m_shared.m_maxStackSize));
				}
				due[i] = CityDeliveries.Due(window, outOfIt, filled, leftToHelpers, handsOver);
				anyDue |= due[i];
				urgent |= (due[i] && outOfIt && !leftToHelpers);
				if (leftToHelpers && !due[i] && order != null && (outOfIt || window || filled))
				{
					NoteDeliveryLeft(item, (outOfIt ? "a household out of it" : (window ? "end of work" : "the chest it's delivered from full")));
				}
			}
			List<string> going = new List<string>();
			for (int i = 0; i < items.Length; i++)
			{
				if (CityDeliveries.GoesAlong(due[i], anyDue, CityWorkOrders.Find(orders, CityWorkOrders.Kind.Deliver, items[i]) != null))
				{
					going.Add(items[i]);
				}
			}
			bool backup = (anyDue && CityDeliveries.CarriesBackup(profession, helping, leftToHelpers, CityFood.Of(village) != CityFood.Level.Enough));
			List<string> held = PlanClaimed(profession, going, chests, backup, int.MaxValue, out List<DeliveryStop> pickups, out List<DeliveryStop> drops);
			if (drops.Count == 0)
			{
				return(null);
			}
			string why = ((window && !leftToHelpers) ? "end of work" : (urgent ? "a household out of it" : "a chest it's delivered from full"));
			TestLog.Count("Delivery trips, by why", (helping ? "for the " + CityProfessions.Name(profession) + ", " : "") + why);
			if (drops.Exists((DeliveryStop drop) => CityFood.BackupFood(drop.Item, CityKind.IsHarbor(village))))
			{
				TestLog.Count("City", "Delivery trips carrying backup food while the city is low on food");
			}
			return(new DeliverJob(this, pickups, drops, held, false));
		}

		/// <summary>
		/// Plans a trip of some items and claims the city's Deliver orders for them (see DeliveryFor), leaving out those
		/// another viking holds or it can't claim, and giving back those it plans no delivery of
		/// </summary>
		/// <param name="profession">The profession whose food and mead go out</param>
		/// <param name="going">The items to deliver, their prefabs</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="backup">Whether the trip carries the city's backup food along (see PlanBackupDeliveries)</param>
		/// <param name="most">The most buildings it goes to, those most in need of the items first (see
		/// CityDeliveries.ShortTrip), or int.MaxValue for all of them</param>
		/// <param name="pickups">Set to the chests it takes from and how many of each item</param>
		/// <param name="drops">Set to the chests it delivers to and how many of each item, none with nothing to
		/// deliver</param>
		/// <returns>The items whose orders it holds, their prefabs</returns>
		private List<string> PlanClaimed(CityProfessions.Profession profession, List<string> going, List<Container> chests, bool backup, int most, out List<DeliveryStop> pickups, out List<DeliveryStop> drops)
		{
			pickups = new List<DeliveryStop>();
			List<string> free = going.FindAll((string item) => !DeliveryHeldByOther(item));
			List<DeliveryStop> plan = ((free.Count > 0 || backup) ? PlanDeliveries(profession, free, chests, pickups, backup, most) : new List<DeliveryStop>());
			List<string> planned = free.FindAll((string item) => plan.Exists((DeliveryStop drop) => drop.Item == item));
			List<string> held = planned.FindAll((string item) => HoldDelivery(item));
			if (held.Count < planned.Count)
			{
				pickups.Clear();
				plan = ((held.Count > 0 || backup) ? PlanDeliveries(profession, held, chests, pickups, backup, most) : new List<DeliveryStop>());
			}
			foreach (string item in CityDeliveries.Delivered(held, plan.ConvertAll((DeliveryStop drop) => drop.Item)))
			{
				GiveBackOrder(CityWorkOrders.Kind.Deliver, item);
				held.Remove(item);
			}
			drops = plan;
			return(held);
		}

		/// <summary>
		/// Checks whether another viking holds the city's Deliver order for an item, so a trip leaves it out, counting it
		/// for the test log
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when another does</returns>
		private bool DeliveryHeldByOther(string item)
		{
			if (!CityOrderClaims.ClaimedByOther(village, new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Deliver, Item = item }, nview.GetZDO().m_uid))
			{
				return(false);
			}
			TestLog.Count("Delivery items left out, by item and why", item + ": another viking holds the city's Deliver order for it");
			return(true);
		}

		/// <summary>
		/// Claims the city's Deliver order for an item a trip delivers (see HoldOrder), counting for the test log an item
		/// left out because the city's game hasn't answered its claim yet, or another viking claimed it first
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when the viking holds it</returns>
		private bool HoldDelivery(string item)
		{
			if (HoldOrder(CityWorkOrders.Kind.Deliver, item))
			{
				return(true);
			}
			TestLog.Count("Delivery items left out, by item and why", item + ": the city's game hasn't answered its claim on the Deliver order yet, or another viking claimed it first");
			return(false);
		}

		/// <summary>
		/// Works out one trip's deliveries of the items a deliverer delivers (see FindDeliveryWork) - the chests it takes
		/// each from and how many, and the chests it delivers each to and how many. What a city's Jarl already carries to a
		/// building (see JarlBrings) counts as there
		/// </summary>
		/// <param name="profession">The deliverer's profession</param>
		/// <param name="items">The items going out, their prefabs</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="pickups">Given the chests it takes the items from and how many of each</param>
		/// <param name="backup">Whether the trip carries the city's backup food along (see PlanBackupDeliveries)</param>
		/// <param name="most">The most buildings it goes to, those most in need of the items first (see
		/// CityDeliveries.ShortTrip), or int.MaxValue for all of them</param>
		/// <returns>The chests it delivers to and how many of each item, none when nothing is short or it can carry
		/// nothing</returns>
		private List<DeliveryStop> PlanDeliveries(CityProfessions.Profession profession, List<string> items, List<Container> chests, List<DeliveryStop> pickups, bool backup, int most)
		{
			List<DeliveryStop> drops = new List<DeliveryStop>();
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			List<Container> destinations = chests.FindAll((Container chest) => CityDeliveries.DeliversTo(profession, CityChests.RoleNameOf(chest)) && !Avoided(chest.m_nview.GetZDO().m_uid));
			Vector3 here = transform.position;
			destinations.Sort((Container a, Container b) => Vector3.Distance(a.transform.position, here).CompareTo(Vector3.Distance(b.transform.position, here)));
			Dictionary<Container, Vector3Int> residents = new Dictionary<Container, Vector3Int>();
			Inventory inventory = humanoid.GetInventory();
			float weightLeft = body.GetMaxCarryWeight() - inventory.GetTotalWeight();
			int slotsLeft = inventory.m_width * inventory.m_height - inventory.m_inventory.Count;
			CityLedger ledger = CityLedger.Of(village);
			List<CityJarlTrip.Stop> bringing = JarlBringing();
			if (most != int.MaxValue)
			{
				destinations = MostInNeed(destinations, items, chests, ledger, residents, bringing, dayLength, most);
			}
			foreach (string item in items)
			{
				int keptBack = CityDeliveries.KeptBack(ledger, item);
				Container from = DeliverySource(item, chests, keptBack, out ItemDrop.ItemData sample);
				if (sample == null)
				{
					continue;
				}
				int sourceHeld = CityChests.Held(from, item) - keptBack;
				int maxStack = Mathf.Max(1, sample.m_shared.m_maxStackSize);
				float burnTime = (CityFood.DietFood(item) ? CityFood.BurnTime(item) : 0f);
				int planned = 0;
				foreach (Container to in destinations)
				{
					Vector3Int living = LivingAt(to, residents);
					int shortBy = CityDeliveries.Target(item, living.x, living.y, dayLength, burnTime, CityFood.DietOf(village), living.z) - HeldInBuilding(chests, to, item) - JarlBrings(to, (string name) => name == item, bringing) - PlannedInBuilding(drops, to, item);
					shortBy = Mathf.Min(shortBy, CityChests.RoomIn(CityChests.KeepsOf(to), to, sample));
					int take = DeliveryTake(shortBy, sourceHeld - planned, weightLeft, sample.m_shared.m_weight, planned, maxStack, slotsLeft);
					if (take <= 0)
					{
						continue;
					}
					drops.Add(new DeliveryStop { Chest = to, Item = item, Count = take });
					planned += take;
					weightLeft -= take * sample.m_shared.m_weight;
				}
				if (planned > 0)
				{
					pickups.Add(new DeliveryStop { Chest = from, Item = item, Count = planned });
					slotsLeft -= (planned + maxStack - 1) / maxStack;
				}
			}
			if (backup)
			{
				PlanBackupDeliveries(destinations, chests, residents, bringing, dayLength, drops, pickups, weightLeft, slotsLeft);
			}
			return(drops);
		}

		/// <summary>
		/// Finds the chest a trip takes an item from - the nearest one it's kept in that holds more than it keeps back
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="keptBack">How many of it the chest keeps back (see CityDeliveries.KeptBack)</param>
		/// <param name="sample">Set to a stack of it in the chest, or null when there's no such chest</param>
		/// <returns>The chest, or null when none has any to spare</returns>
		private Container DeliverySource(string item, List<Container> chests, int keptBack, out ItemDrop.ItemData sample)
		{
			Container from = Nearest(chests.FindAll((Container chest) => CityChests.RoleNameOf(chest) == CityDeliveries.Sources[item] && CityChests.Held(chest, item) > keptBack && !Avoided(chest.m_nview.GetZDO().m_uid)));
			sample = ((from != null) ? from.GetInventory().GetAllItems().Find((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == item) : null);
			return(from);
		}

		/// <summary>
		/// Gets those living in a chest's building, counting them the first time (see Residents)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="residents">Those living in each chest's building already counted, on the PC and NPC vikings' diets
		/// and the Dvergr on neither, added to</param>
		/// <returns>How many live there, the same way</returns>
		private Vector3Int LivingAt(Container chest, Dictionary<Container, Vector3Int> residents)
		{
			if (!residents.TryGetValue(chest, out Vector3Int living))
			{
				Residents(chest.transform.position, out int pcs, out int npcs, out int dvergr);
				living = new Vector3Int(pcs, npcs, dvergr);
				residents[chest] = living;
			}
			return(living);
		}

		/// <summary>
		/// Narrows a trip's chests to those of the buildings most in need of what it can deliver (see
		/// CityDeliveries.ShortTrip), the building most in need first
		/// </summary>
		/// <param name="destinations">The chests, nearest first</param>
		/// <param name="items">The items going out, their prefabs</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="ledger">The city's ledger, or null before it's counted</param>
		/// <param name="residents">Those living in each chest's building already counted (see LivingAt), added to</param>
		/// <param name="bringing">What a city's Jarl is bringing already (see JarlBringing)</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="most">The most buildings to keep</param>
		/// <returns>The chests of the buildings it goes to</returns>
		private List<Container> MostInNeed(List<Container> destinations, List<string> items, List<Container> chests, CityLedger ledger, Dictionary<Container, Vector3Int> residents, List<CityJarlTrip.Stop> bringing, float dayLength, int most)
		{
			List<ItemDrop.ItemData> samples = new List<ItemDrop.ItemData>();
			foreach (string item in items)
			{
				DeliverySource(item, chests, CityDeliveries.KeptBack(ledger, item), out ItemDrop.ItemData sample);
				if (sample != null)
				{
					samples.Add(sample);
				}
			}
			List<List<Container>> places = new List<List<Container>>();
			foreach (Container chest in destinations)
			{
				List<Container> place = places.Find((List<Container> known) => SameBuilding(known[0], chest));
				if (place == null)
				{
					place = new List<Container>();
					places.Add(place);
				}
				place.Add(chest);
			}
			CityFood.Diet diet = CityFood.DietOf(village);
			List<CityDeliveries.PlaceNeed> needs = new List<CityDeliveries.PlaceNeed>();
			foreach (List<Container> place in places)
			{
				Vector3Int living = LivingAt(place[0], residents);
				CityDeliveries.PlaceNeed need = new CityDeliveries.PlaceNeed { Left = 1f };
				foreach (ItemDrop.ItemData sample in samples)
				{
					string item = sample.m_dropPrefab.name;
					int target = CityDeliveries.Target(item, living.x, living.y, dayLength, (CityFood.DietFood(item) ? CityFood.BurnTime(item) : 0f), diet, living.z);
					int has = HeldInBuilding(chests, place[0], item) + JarlBrings(place[0], (string name) => name == item, bringing);
					int room = 0;
					foreach (Container chest in place)
					{
						room += Mathf.Min(Mathf.Max(0, target), CityChests.RoomIn(CityChests.KeepsOf(chest), chest, sample));
					}
					int shortBy = Mathf.Min(target - has, room);
					if (shortBy > 0)
					{
						need.Short += shortBy;
						need.Left = Mathf.Min(need.Left, (float)has / target);
					}
				}
				needs.Add(need);
			}
			List<Container> kept = new List<Container>();
			foreach (int index in CityDeliveries.ShortTrip(needs, most))
			{
				kept.AddRange(places[index]);
			}
			return(kept);
		}

		/// <summary>
		/// One food of the city's backup food a trip can take (see PlanBackupDeliveries) - a stack of it, and how many
		/// each chest storing it holds
		/// </summary>
		private class BackupStock
		{
			public ItemDrop.ItemData Sample;
			public List<KeyValuePair<Container, int>> Sources = new List<KeyValuePair<Container, int>>();
			public int Count;
		}

		/// <summary>
		/// Adds the city's backup food (see CityFood.BackupFood) to a trip while the city is low on food - from the
		/// chests storing it (see CityChests.StoresBackupFood), the most health first, to the chests of the trip's places
		/// that take it (see CityChests.TakesBackupFood), so each place has CityDeliveries.BackupTarget of food for those
		/// on the PC vikings' diet who live there, its meals and backup food alike. When there's too little for all of
		/// them, it's shared by how short each is (see CityDeliveries.BackupShares)
		/// </summary>
		/// <param name="destinations">The chests the trip delivers to, nearest first</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="residents">Those living in each chest's building already counted, on the PC and NPC vikings'
		/// diets and the Dvergr on neither, filled in for the rest</param>
		/// <param name="bringing">What a city's Jarl is bringing already (see JarlBringing)</param>
		/// <param name="dayLength">How long a day lasts, in seconds</param>
		/// <param name="drops">The trip's deliveries so far, added to</param>
		/// <param name="pickups">The chests it takes from so far, added to</param>
		/// <param name="weightLeft">How much more weight the viking can carry</param>
		/// <param name="slotsLeft">How many of its inventory's slots are free, past what the trip already takes</param>
		private void PlanBackupDeliveries(List<Container> destinations, List<Container> chests, Dictionary<Container, Vector3Int> residents, List<CityJarlTrip.Stop> bringing, float dayLength, List<DeliveryStop> drops, List<DeliveryStop> pickups, float weightLeft, int slotsLeft)
		{
			List<BackupStock> stocks = BackupStocks(chests);
			if (stocks.Count == 0)
			{
				return;
			}
			// Each building's need counts once, at its first chest taking backup food
			List<Container> takers = destinations.FindAll((Container chest) => CityChests.KeepsOf(chest) is CityChests.Kept[] keeps && CityChests.TakesBackupFood(keeps));
			float mealsPerDay = CityFood.MealsPerDay(dayLength, System.Array.ConvertAll(CityFood.PCDiet(CityFood.DietOf(village)), CityFood.BurnTime));
			List<Container> places = new List<Container>();
			List<int> needs = new List<int>();
			foreach (Container to in takers)
			{
				if (places.Exists((Container place) => SameBuilding(place, to)))
				{
					continue;
				}
				Vector3Int living = LivingAt(to, residents);
				places.Add(to);
				needs.Add(CityDeliveries.BackupTarget(living.x, mealsPerDay) - PCFoodInBuilding(chests, to, drops) - JarlBrings(to, PCFood, bringing));
			}
			int available = 0;
			foreach (BackupStock stock in stocks)
			{
				available += stock.Count;
			}
			int[] shares = CityDeliveries.BackupShares(needs.ToArray(), available);
			foreach (BackupStock stock in stocks)
			{
				string item = stock.Sample.m_dropPrefab.name;
				int maxStack = Mathf.Max(1, stock.Sample.m_shared.m_maxStackSize);
				int planned = 0;
				foreach (Container to in takers)
				{
					int place = places.FindIndex((Container first) => SameBuilding(first, to));
					if (place < 0 || shares[place] <= 0)
					{
						continue;
					}
					int shortBy = Mathf.Min(shares[place], CityChests.RoomIn(CityChests.KeepsOf(to), to, stock.Sample, true) - PlannedInBuilding(drops, to, item));
					int take = DeliveryTake(shortBy, stock.Count - planned, weightLeft, stock.Sample.m_shared.m_weight, planned, maxStack, slotsLeft);
					if (take <= 0)
					{
						continue;
					}
					drops.Add(new DeliveryStop { Chest = to, Item = item, Count = take });
					shares[place] -= take;
					planned += take;
					weightLeft -= take * stock.Sample.m_shared.m_weight;
				}
				if (planned <= 0)
				{
					continue;
				}
				slotsLeft -= (planned + maxStack - 1) / maxStack;
				int left = planned;
				foreach (KeyValuePair<Container, int> source in stock.Sources)
				{
					int count = Mathf.Min(left, source.Value);
					if (count > 0)
					{
						pickups.Add(new DeliveryStop { Chest = source.Key, Item = item, Count = count });
						left -= count;
					}
				}
			}
		}

		/// <summary>
		/// Lists the city's backup food in the chests storing it (see CityChests.StoresBackupFood), each food with the
		/// chests holding it nearest first, the most health first (see VikingFood.StrongestOrder)
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <returns>The foods</returns>
		private List<BackupStock> BackupStocks(List<Container> chests)
		{
			Dictionary<string, BackupStock> found = new Dictionary<string, BackupStock>();
			bool harbor = (CityKind.BaseOf(village.Zdo) == CityKind.Harbor);
			Vector3 here = transform.position;
			List<Container> stores = chests.FindAll((Container chest) => CityChests.KeepsOf(chest) is CityChests.Kept[] keeps && CityChests.StoresBackupFood(keeps) && !Avoided(chest.m_nview.GetZDO().m_uid));
			stores.Sort((Container a, Container b) => Vector3.Distance(a.transform.position, here).CompareTo(Vector3.Distance(b.transform.position, here)));
			foreach (Container chest in stores)
			{
				Dictionary<string, int> held = new Dictionary<string, int>();
				foreach (ItemDrop.ItemData stored in chest.GetInventory().GetAllItems())
				{
					if (!VikingFood.IsFood(stored) || !CityFood.BackupFood(PrefabNames.Of(stored.m_dropPrefab), harbor))
					{
						continue;
					}
					string name = stored.m_dropPrefab.name;
					if (!found.TryGetValue(name, out BackupStock stock))
					{
						stock = new BackupStock { Sample = stored };
						found[name] = stock;
					}
					stock.Count += stored.m_stack;
					held[name] = (held.TryGetValue(name, out int count) ? count : 0) + stored.m_stack;
				}
				foreach (KeyValuePair<string, int> food in held)
				{
					found[food.Key].Sources.Add(new KeyValuePair<Container, int>(chest, food.Value));
				}
			}
			List<BackupStock> stocks = new List<BackupStock>(found.Values);
			stocks.Sort((BackupStock a, BackupStock b) => VikingFood.StrongestOrder(a.Sample.m_shared.m_food, a.Sample.m_shared.m_foodRegen, b.Sample.m_shared.m_food, b.Sample.m_shared.m_foodRegen));
			return(stocks);
		}

		/// <summary>
		/// Checks whether two chests are in the same building of the city's, or are the same chest
		/// </summary>
		/// <param name="a">The first chest</param>
		/// <param name="b">The second chest</param>
		/// <returns>True when they are</returns>
		private bool SameBuilding(Container a, Container b)
		{
			if (a == b)
			{
				return(true);
			}
			foreach (VillagePaths.House house in village.Houses)
			{
				if (Village.InHouse(house, a.transform.position, DeliveryHousePadding))
				{
					return(Village.InHouse(house, b.transform.position, DeliveryHousePadding));
				}
			}
			return(false);
		}

		/// <summary>
		/// Counts the food for those on the PC vikings' diet the chests food is delivered to in a chest's building hold
		/// between them (see HeldInBuilding), and that a trip already delivers there - the city's meals of their diet and
		/// its backup food (see CityFood.BackupFood)
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="to">The chest</param>
		/// <param name="drops">The trip's deliveries so far</param>
		/// <returns>How many</returns>
		private int PCFoodInBuilding(List<Container> chests, Container to, List<DeliveryStop> drops)
		{
			int food = 0;
			foreach (Container chest in chests)
			{
				if (!SameBuilding(to, chest) || System.Array.IndexOf(CityDeliveries.Destinations, CityChests.RoleNameOf(chest)) < 0)
				{
					continue;
				}
				foreach (ItemDrop.ItemData stored in chest.GetInventory().GetAllItems())
				{
					if (VikingFood.IsFood(stored) && PCFood(PrefabNames.Of(stored.m_dropPrefab)))
					{
						food += stored.m_stack;
					}
				}
			}
			foreach (DeliveryStop drop in drops)
			{
				if (PCFood(drop.Item) && SameBuilding(to, drop.Chest))
				{
					food += drop.Count;
				}
			}
			return(food);
		}

		/// <summary>
		/// Checks whether a food is one those on the PC vikings' diet eat while the city is low on food - their diet's or
		/// the city's backup food (see CityFood.Eats)
		/// </summary>
		/// <param name="prefab">The food's prefab</param>
		/// <returns>True when it is</returns>
		private bool PCFood(string prefab)
		{
			return(prefab != null && (CityFood.InDiet(prefab, false, CityFood.DietOf(village)) || CityFood.BackupFood(prefab, CityKind.BaseOf(village.Zdo) == CityKind.Harbor)));
		}

		/// <summary>
		/// Finds the city's building a chest is in
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="building">Set to the building</param>
		/// <returns>False when it's in none</returns>
		private bool BuildingOf(Container chest, out VillagePaths.House building)
		{
			foreach (VillagePaths.House house in village.Houses)
			{
				if (Village.InHouse(house, chest.transform.position, DeliveryHousePadding))
				{
					building = house;
					return(true);
				}
			}
			building = default;
			return(false);
		}

		/// <summary>
		/// Counts how many of an item a trip already delivers to a chest, or to the other chests in its building (see
		/// HeldInBuilding)
		/// </summary>
		/// <param name="drops">The trip's deliveries so far</param>
		/// <param name="to">The chest</param>
		/// <param name="item">The item's prefab</param>
		/// <returns>How many</returns>
		private int PlannedInBuilding(List<DeliveryStop> drops, Container to, string item)
		{
			bool inHouse = BuildingOf(to, out VillagePaths.House home);
			int planned = 0;
			foreach (DeliveryStop drop in drops)
			{
				if (drop.Item == item && (drop.Chest == to || (inHouse && Village.InHouse(home, drop.Chest.transform.position, DeliveryHousePadding))))
				{
					planned += drop.Count;
				}
			}
			return(planned);
		}

		/// <summary>
		/// Checks whether the chest an item is delivered from has filled - with room for less than a stack of it, so the
		/// Chef's or Baker's next batch of it wouldn't fit (see VillageLife.CityMealCraftsMost)
		/// </summary>
		/// <param name="room">How many more of it the chest takes, or int.MaxValue when there's no such chest</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <returns>True when it has</returns>
		internal static bool SourceFilled(int room, int maxStack)
		{
			return(room != int.MaxValue && room < Mathf.Max(1, maxStack));
		}

		/// <summary>
		/// Checks whether a chest a city's Chef fetches for from the farm has run short - holding less than a stack of
		/// the item, so the meals it makes from the chests by its stations would soon run out (see CookJob)
		/// </summary>
		/// <param name="held">How many of the item the chest holds</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <returns>True when it has</returns>
		internal static bool FetchShort(int held, int maxStack)
		{
			return(held < Mathf.Max(1, maxStack));
		}

		/// <summary>
		/// Works out how many of an item a deliverer takes for a chest on its trip - what the chest is short of, up to
		/// what the chests it's kept in still hold past what the trip already takes, what it can still carry of it and
		/// what fits in its inventory's free slots past the stacks it already takes
		/// </summary>
		/// <param name="shortBy">How many the chest is short of and has room for</param>
		/// <param name="sourceLeft">How many the chest it's kept in still holds past what the trip already takes</param>
		/// <param name="weightLeft">How much more weight it can carry</param>
		/// <param name="weight">How much one weighs</param>
		/// <param name="planned">How many of it the trip already takes</param>
		/// <param name="maxStack">How many of it make a stack</param>
		/// <param name="slotsLeft">How many of its inventory's slots are free, past what the trip's other items take</param>
		/// <returns>How many, or 0</returns>
		internal static int DeliveryTake(int shortBy, int sourceLeft, float weightLeft, float weight, int planned, int maxStack, int slotsLeft)
		{
			int take = Mathf.Min(shortBy, sourceLeft);
			if (weight > 0f)
			{
				take = Mathf.Min(take, Mathf.FloorToInt(weightLeft / weight));
			}
			int size = Mathf.Max(1, maxStack);
			int fits = ((planned + size - 1) / size + Mathf.Max(0, slotsLeft)) * size - planned;
			return(Mathf.Max(0, Mathf.Min(take, fits)));
		}

		/// <summary>
		/// Works out how many of an item the farm can spare from the chests it's kept in there - all but what the fields
		/// still hold back to plant with (see FieldHeld), less what the city's other vikings carry toward that
		/// </summary>
		/// <param name="onFarm">How many the farm's chests of it hold</param>
		/// <param name="fieldHeld">How many the fields hold back (see VillageLife.FieldHeld)</param>
		/// <param name="carried">How many the city's other vikings carry</param>
		/// <returns>How many, or 0</returns>
		internal static int FarmSpare(int onFarm, int fieldHeld, int carried)
		{
			return(Mathf.Max(0, onFarm - Mathf.Max(0, fieldHeld - carried)));
		}

		/// <summary>
		/// Works out how many of a fetch's item the farm can spare (see FarmSpare) from its chests the item is kept in
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="fetch">The fetch</param>
		/// <returns>How many</returns>
		private int FarmSpare(List<Container> chests, CityDeliveries.Fetch fetch)
		{
			int onFarm = 0;
			foreach (Container chest in chests)
			{
				if (System.Array.IndexOf(fetch.From, CityChests.RoleNameOf(chest)) >= 0)
				{
					onFarm += CityChests.Held(chest, fetch.Item);
				}
			}
			int fieldHeld = FieldHeld(village, fetch.Item);
			return(FarmSpare(onFarm, fieldHeld, ((fieldHeld > 0) ? CarriedByOthers(fetch.Item) : 0)));
		}

		/// <summary>
		/// Finds something for a city's Chef or Maintenance Worker to fetch from the farm (see CityDeliveries.Fetches),
		/// by its own profession or the one it works at today (see DayProfession) - onions or lox meat for the
		/// Cookhouse's chest of it while it has room, from the Farmhouse's chests holding some, as much as it takes,
		/// they can carry and the farm can spare past what the fields hold back to plant with (see FarmSpare), once they
		/// hold the city's Fetch order for it (see ClaimOrder)
		/// </summary>
		/// <param name="shortOnly">True to fetch only for a chest that has run short (see FetchShort)</param>
		/// <returns>The job, or null when the chests are full or the farm has none</returns>
		private Job FindFetchWork(bool shortOnly = false)
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			bool harbor = CityKind.IsHarbor(village);
			CityDeliveries.Fetch[] fetches = CityDeliveries.Fetches(CityProfessions.Of(nview.GetZDO()), harbor);
			if (fetches.Length == 0)
			{
				fetches = CityDeliveries.Fetches(DayProfession(), harbor);
			}
			if (fetches.Length == 0)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			foreach (CityDeliveries.Fetch fetch in fetches)
			{
				string why = FetchBlock(fetch, chests, shortOnly, out Container from, out Container to, out int take);
				if (why == FetchHeldForPlanting)
				{
					TestLog.Count("Farm fetches left for the planting, by item", fetch.Item);
				}
				if (why == null && !ClaimOrder(CityWorkOrders.Kind.Fetch, fetch.Item))
				{
					why = ((CityWorkOrders.Find(CityWorkOrders.Of(village), CityWorkOrders.Kind.Fetch, fetch.Item) == null) ? "the city has no Fetch order for it open" : "another viking holds the city's Fetch order for it, or the city's game hasn't answered its claim yet");
				}
				if (why != null)
				{
					NoteFetchSkip(fetch, shortOnly, why);
					continue;
				}
				return(new SortChestsJob(this, from, to, fetch.Item, take, ChestRun.Fetch));
			}
			return(null);
		}

		/// <summary>
		/// Why a farm fetch isn't taken when the farm's chests hold only what the fields hold back to plant with (see
		/// FarmSpare)
		/// </summary>
		private const string FetchHeldForPlanting = "the farm's chests hold only what the fields hold back to plant with";

		/// <summary>
		/// Works out a farm fetch for the viking (see FindFetchWork) - the chest it fetches for, the farm's chest it takes
		/// from and how many - or why there's none, before it claims the city's Fetch order, which keeps any other viking
		/// from the same fetch
		/// </summary>
		/// <param name="fetch">The fetch</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="shortOnly">True to fetch only for a chest that has run short (see FetchShort)</param>
		/// <param name="from">Given the farm's chest it takes from, or null</param>
		/// <param name="to">Given the chest it fetches for, or null</param>
		/// <param name="take">Given how many it takes, or 0</param>
		/// <returns>Why there's no fetch, or null when there is one</returns>
		private string FetchBlock(CityDeliveries.Fetch fetch, List<Container> chests, bool shortOnly, out Container from, out Container to, out int take)
		{
			from = null;
			take = 0;
			to = chests.Find((Container chest) => CityChests.RoleNameOf(chest) == fetch.To);
			if (to == null)
			{
				return("the chest it fetches for isn't among those it may use - not loaded, open by another viking or left alone after a miss");
			}
			if (Avoided(to.m_nview.GetZDO().m_uid))
			{
				return("it's leaving the chest it fetches for alone after a miss");
			}
			from = Nearest(chests.FindAll((Container chest) => System.Array.IndexOf(fetch.From, CityChests.RoleNameOf(chest)) >= 0 && CityChests.Held(chest, fetch.Item) > 0 && !Avoided(chest.m_nview.GetZDO().m_uid)));
			ItemDrop.ItemData sample = ((from != null) ? from.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == fetch.Item) : null);
			if (sample == null)
			{
				return("none of the farm's chests it may use holds any");
			}
			int room = CityChests.RoomIn(CityChests.KeepsOf(to), to, sample);
			if (room <= 0)
			{
				return("the chest it fetches for is full");
			}
			if (shortOnly && !FetchShort(CityChests.Held(to, fetch.Item), sample.m_shared.m_maxStackSize))
			{
				return("the chest it fetches for holds a stack or more");
			}
			take = Mathf.Min(room, FarmSpare(chests, fetch));
			if (take <= 0)
			{
				return(FetchHeldForPlanting);
			}
			return(null);
		}

		/// <summary>
		/// For the log, why each farm fetch the viking passed over was last written and the game hour it was, by the
		/// item and whether it looked only for a chest that has run short (see NoteFetchSkip)
		/// </summary>
		private readonly Dictionary<string, KeyValuePair<string, int>> fetchSkips = new Dictionary<string, KeyValuePair<string, int>>();

		/// <summary>
		/// Counts a farm fetch the viking passed over, by the item and why, and in a test run or debug mode writes it -
		/// once a game hour for each item, or as soon as why changes - with what the chest it fetches for and the farm's
		/// chests hold, what the fields hold back, what the city's other vikings carry and the city's Fetch order for it
		/// </summary>
		/// <param name="fetch">The fetch</param>
		/// <param name="shortOnly">Whether it looked only for a chest that has run short (see FetchShort)</param>
		/// <param name="why">Why it passed it over</param>
		private void NoteFetchSkip(CityDeliveries.Fetch fetch, bool shortOnly, string why)
		{
			if ((!TestLog.On && !Player.m_debugMode) || EnvMan.instance == null)
			{
				return;
			}
			TestLog.Count("Farm fetches passed over, by item and why", fetch.Item + ": " + why);
			int hour = EnvMan.instance.GetDay() * 24 + Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * 24f);
			string key = fetch.Item + (shortOnly ? ":short" : "");
			if (fetchSkips.TryGetValue(key, out KeyValuePair<string, int> last) && last.Key == why && last.Value == hour)
			{
				return;
			}
			fetchSkips[key] = new KeyValuePair<string, int>(why, hour);
			Plugin.Log.LogInfo("Fetch: " + TestLog.Name(humanoid) + " (" + LogJobName() + ") takes no " + (shortOnly ? "fetch for a short chest" : "farm fetch") + " of " + fetch.Item + " for " + fetch.To + " - " + why + "; " + DescribeFetchStock(fetch));
		}

		/// <summary>
		/// Describes for the log where a farm fetch's item is - what the chest it fetches for and each of the farm's
		/// chests of it hold, those the viking may not use marked, what the fields hold back, what the city's other
		/// vikings carry, by viking, and the city's Fetch order for it with who holds its claim
		/// </summary>
		/// <param name="fetch">The fetch</param>
		/// <returns>The description</returns>
		private string DescribeFetchStock(CityDeliveries.Fetch fetch)
		{
			List<Container> usable = UsableChests();
			int toHeld = 0;
			List<string> farm = new List<string>();
			foreach (Container chest in VillageChests(village))
			{
				string role = CityChests.RoleNameOf(chest);
				if (role == fetch.To)
				{
					toHeld += CityChests.Held(chest, fetch.Item);
				}
				else if (System.Array.IndexOf(fetch.From, role) >= 0)
				{
					farm.Add(role + " at " + Coords.Of(chest.transform.position) + " " + CityChests.Held(chest, fetch.Item) + (usable.Contains(chest) ? "" : " (not one it may use)"));
				}
			}
			List<string> carriers = new List<string>();
			foreach (Character character in village.Vikings())
			{
				Humanoid other = character as Humanoid;
				if (other == null || other == humanoid)
				{
					continue;
				}
				int carried = 0;
				foreach (ItemDrop.ItemData item in CarriedBy(other))
				{
					if (item.m_dropPrefab != null && item.m_dropPrefab.name == fetch.Item && !VikingItems.IsProp(item))
					{
						carried += item.m_stack;
					}
				}
				if (carried > 0)
				{
					carriers.Add(TestLog.Name(other) + " " + carried);
				}
			}
			CityWorkOrders.Order order = CityWorkOrders.Find(CityWorkOrders.Of(village), CityWorkOrders.Kind.Fetch, fetch.Item);
			string farmText = ((farm.Count > 0) ? string.Join(", ", farm) : "none loaded");
			string carriedText = ((carriers.Count > 0) ? string.Join(", ", carriers) : "none");
			string orderText = ((order != null) ? "open for " + order.Amount + DescribeOrderClaim(order) : "not open");
			return(fetch.To + " holds " + toHeld + ", the farm's chests of it " + farmText + ", the fields hold back " + FieldHeld(village, fetch.Item) + ", the city's other vikings carry " + carriedText + ", the city's Fetch order for it " + orderText);
		}

		/// <summary>
		/// For the log, the game hour a city's viking last wrote up a meal it couldn't make for want of an item it
		/// fetches from the farm, counted from the first day's (see NoteFetchMealMiss), or -1 before it has
		/// </summary>
		private int fetchMealMissHour = -1;

		/// <summary>
		/// Counts a city's viking making no meal for want of an item its profession fetches from the farm (see
		/// CityDeliveries.Fetches) while the city's Fetch order for it is open, and in a test run or debug mode writes it,
		/// once a game hour - where the item is (see DescribeFetchStock) and what its look for a fetch for a short chest
		/// finds now (see FetchBlock)
		/// </summary>
		/// <param name="made">The food it makes no more of</param>
		/// <param name="missing">The item the meal is short of, its prefab</param>
		/// <param name="near">Whether it made the meal only from the chests by its cooking stations</param>
		private void NoteFetchMealMiss(string made, string missing, bool near)
		{
			if ((!TestLog.On && !Player.m_debugMode) || village == null || !village.IsCity() || EnvMan.instance == null)
			{
				return;
			}
			CityDeliveries.Fetch[] fetches = CityDeliveries.Fetches(CityProfessions.Of(nview.GetZDO()), CityKind.IsHarbor(village));
			int index = System.Array.FindIndex(fetches, (CityDeliveries.Fetch candidate) => candidate.Item == missing);
			if (index < 0 || CityWorkOrders.Find(CityWorkOrders.Of(village), CityWorkOrders.Kind.Fetch, missing) == null)
			{
				return;
			}
			TestLog.Count("Meals not made for want of a farm fetch, by food and item", made + ": " + missing);
			int hour = EnvMan.instance.GetDay() * 24 + Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * 24f);
			if (hour == fetchMealMissHour)
			{
				return;
			}
			fetchMealMissHour = hour;
			CityDeliveries.Fetch fetch = fetches[index];
			string why = FetchBlock(fetch, UsableChests(), true, out Container from, out Container to, out int take);
			string look = (why ?? "it would take " + take + " from " + CityChests.RoleNameOf(from) + " at " + Coords.Of(from.transform.position));
			Plugin.Log.LogInfo("Fetch: " + TestLog.Name(humanoid) + " makes no " + made + (near ? " from the chests by its cooking stations" : "") + " for want of " + missing + " - " + DescribeFetchStock(fetch) + "; its look for a fetch for a short chest: " + look);
		}

		/// <summary>
		/// Counts how many of an item the chests food and mead are delivered to in a chest's building hold between them -
		/// the barracks' 5 food chests, say - or the chest alone when it's in none
		/// </summary>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="to">The chest</param>
		/// <param name="item">The item's prefab</param>
		/// <returns>How many</returns>
		private int HeldInBuilding(List<Container> chests, Container to, string item)
		{
			foreach (VillagePaths.House house in village.Houses)
			{
				if (!Village.InHouse(house, to.transform.position, DeliveryHousePadding))
				{
					continue;
				}
				int held = 0;
				foreach (Container chest in chests)
				{
					if (System.Array.IndexOf(CityDeliveries.Destinations, CityChests.RoleNameOf(chest)) >= 0 && Village.InHouse(house, chest.transform.position, DeliveryHousePadding))
					{
						held += CityChests.Held(chest, item);
					}
				}
				return(held);
			}
			return(CityChests.Held(to, item));
		}

		/// <summary>
		/// Counts the vikings who live in the city's building a point is in - those whose home it is - by the diet they
		/// eat (see CityFood.OnNPCDiet)
		/// </summary>
		/// <param name="point">The point, like a chest's</param>
		/// <param name="pcs">Set to how many on the PC vikings' diet live there</param>
		/// <param name="npcs">Set to how many on the NPC vikings' diet live there</param>
		/// <param name="dvergr">Set to how many PC and NPC Dvergr live there, on neither</param>
		private void Residents(Vector3 point, out int pcs, out int npcs, out int dvergr)
		{
			pcs = 0;
			npcs = 0;
			dvergr = 0;
			foreach (VillagePaths.House house in village.Houses)
			{
				if (!Village.InHouse(house, point, DeliveryHousePadding))
				{
					continue;
				}
				foreach (Character viking in village.Vikings())
				{
					ZNetView view = viking.m_nview;
					if (view == null || !view.IsValid() || Utils.DistanceXZ(view.GetZDO().GetVec3(Village.HomeKey, Vector3.zero), house.Center) > CityHomes.Match)
					{
						continue;
					}
					if (VikingCore.IsVillageDvergr(viking))
					{
						dvergr++;
					}
					else if (CityFood.OnNPCDiet(view.GetZDO()))
					{
						npcs++;
					}
					else
					{
						pcs++;
					}
				}
				return;
			}
		}

		/// <summary>
		/// Counts how many of an item the viking carries as loot
		/// </summary>
		/// <param name="item">The item's prefab</param>
		/// <returns>How many</returns>
		private int CarriedLootOf(string item)
		{
			int count = 0;
			foreach (ItemDrop.ItemData carried in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(carried, CarryLoot) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == item)
				{
					count += carried.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// A city's Chef, Baker or Brewer delivering food and mead (see FindDeliveryWork), or its Maintenance Worker
		/// (see FindDeliveryHelpWork) or Jarl (see FindJarlDelivery) delivering for the Chef or Baker - walking to each
		/// chest the items are kept in and taking what the trip delivers, then to the nearest chest left that it delivers
		/// to and putting in what that chest gets, and on to the next. What it carries is carried as loot, so what's left
		/// when the job ends, early or with a chest out of reach, is still put away in a chest that keeps it - but for the
		/// Jarl's, who goes on with a trip something broke into (see PauseJarlDelivery)
		/// </summary>
		private class DeliverJob : Job
		{
			/// <summary>
			/// Whether it's a trip the city's Jarl makes in their idle time, which any of their own work breaks into
			/// </summary>
			internal readonly bool IdleTime;

			private readonly List<DeliveryStop> pickups;
			private readonly List<DeliveryStop> drops;
			private readonly List<string> held;
			private int pickup;
			private int current = -1;
			private float actAt = -1f;
			private float renewAt;

			/// <summary>
			/// Makes the job, with the city's Deliver orders for its items already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="takes">The chests it takes the items from, and how many of each</param>
			/// <param name="gives">The chests it delivers to, and how many of each item</param>
			/// <param name="claimed">The items whose city's Deliver orders it holds, their prefabs</param>
			/// <param name="idleTime">Whether it's a trip the city's Jarl makes in their idle time</param>
			public DeliverJob(VillageLife owner, List<DeliveryStop> takes, List<DeliveryStop> gives, List<string> claimed, bool idleTime) : base(owner)
			{
				pickups = takes;
				drops = gives;
				held = claimed;
				IdleTime = idleTime;
			}

			/// <summary>
			/// Notes what the city's Jarl is bringing to each chest, so other trips count it on every game (see
			/// CityJarlTrip), while they still hold the claims on the city's Deliver orders for it
			/// </summary>
			public override void Begin()
			{
				if (IdleTime)
				{
					life.jarlDrops = drops;
					life.NoteJarlTrip();
				}
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name, what it takes and how many chests are left to deliver to</returns>
			public override string Describe()
			{
				List<string> items = new List<string>();
				foreach (DeliveryStop stop in pickups)
				{
					items.Add(stop.Count + " " + stop.Item);
				}
				string taking = ((items.Count > 0) ? string.Join(", ", items) : "going on with a trip");
				return("Delivering " + (IdleTime ? "in idle time " : "") + "(" + taking + ", " + drops.Count + ((drops.Count == 1) ? " chest" : " chests") + " left)");
			}

			/// <summary>
			/// Checks whether loot it carries is something it delivers, which goes to the chests it's delivered to
			/// </summary>
			/// <param name="item">The loot</param>
			/// <returns>True when it is</returns>
			public override bool TakesElsewhere(ItemDrop.ItemData item)
			{
				string name = PrefabNames.Of(item);
				return(held.Contains(name) || (IdleTime && drops.Exists((DeliveryStop drop) => drop.Item == name)));
			}

			/// <summary>
			/// Has the viking jog its round, which goes to chests all over the city
			/// </summary>
			/// <returns>True</returns>
			public override bool Jogs()
			{
				return(true);
			}

			/// <summary>
			/// Lists the city's Deliver orders it holds
			/// </summary>
			/// <param name="orders">The orders, added to</param>
			public override void AddOrders(List<CityWorkOrders.Order> orders)
			{
				foreach (string item in held)
				{
					orders.Add(new CityWorkOrders.Order { Kind = CityWorkOrders.Kind.Deliver, Item = item });
				}
			}

			/// <summary>
			/// Takes the items from the chests they're kept in, then puts them in the chests it delivers to, the nearest
			/// first - renewing its claims on the city's Deliver orders every OrderRenewInterval seconds, since a trip can
			/// last longer than a claim (see CityOrderClaims.ClaimSeconds), and giving each back once the last chest of
			/// that item has had its delivery. The city's Jarl gives an item's back as soon as they've been to the chest it's
			/// kept in, so the Maintenance Worker can carry the rest of it while the Jarl walks their few buildings
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once every chest has had its delivery, or it has nothing left to deliver</returns>
			public override bool Tick(float dt)
			{
				if (held.Count > 0 && Time.time >= renewAt)
				{
					renewAt = Time.time + OrderRenewInterval;
					foreach (string item in held)
					{
						life.RenewOrder(CityWorkOrders.Kind.Deliver, item);
					}
				}
				if (pickup < pickups.Count)
				{
					DeliveryStop take = pickups[pickup];
					int reached = Reach(dt, take.Chest);
					if (reached != 0)
					{
						if (reached > 0)
						{
							life.TakeAsLoot(take.Chest, take.Item, take.Count);
						}
						pickup++;
						if (IdleTime && held.Remove(take.Item))
						{
							life.GiveBackOrder(CityWorkOrders.Kind.Deliver, take.Item);
						}
					}
					return(false);
				}
				if (current < 0)
				{
					current = NextDrop();
					if (current < 0)
					{
						return(true);
					}
				}
				DeliveryStop drop = drops[current];
				int at = Reach(dt, drop.Chest);
				if (at == 0)
				{
					return(false);
				}
				if (at > 0)
				{
					Give(drop);
				}
				drops.RemoveAt(current);
				current = -1;
				if (IdleTime)
				{
					life.NoteJarlTrip();
				}
				foreach (string item in CityDeliveries.Delivered(held, drops.ConvertAll((DeliveryStop left) => left.Item)))
				{
					life.GiveBackOrder(CityWorkOrders.Kind.Deliver, item);
					held.Remove(item);
				}
				return(false);
			}

			/// <summary>
			/// Finds the nearest chest left to deliver to with something the viking still carries for it
			/// </summary>
			/// <returns>Its index among the deliveries, or -1 when there's none</returns>
			private int NextDrop()
			{
				return(CityDeliveries.NearestStop(life.transform.position, drops.ConvertAll((DeliveryStop drop) => ((drop.Chest != null && life.CarriedLootOf(drop.Item) > 0) ? drop.Chest.transform.position : (Vector3?)null))));
			}

			/// <summary>
			/// Puts what a chest gets of an item in it, from what the viking carries, counting it for the test log
			/// </summary>
			/// <param name="drop">The chest, the item and how many</param>
			private void Give(DeliveryStop drop)
			{
				int before = life.CarriedLootOf(drop.Item);
				foreach (ItemDrop.ItemData loot in life.humanoid.GetInventory().m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryLoot) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == drop.Item))
				{
					int left = drop.Count - (before - life.CarriedLootOf(drop.Item));
					if (left <= 0)
					{
						break;
					}
					life.PutLoot(drop.Chest, loot, left, false, true);
				}
				TestLog.Count("Delivering", drop.Item, before - life.CarriedLootOf(drop.Item));
				if (IdleTime)
				{
					TestLog.Count("Food the Jarl delivered in their idle time", drop.Item, before - life.CarriedLootOf(drop.Item));
				}
				if (CityFood.BackupFood(drop.Item, CityKind.IsHarbor(life.village)))
				{
					TestLog.Count("City", "Backup food delivered while the city is low on food", before - life.CarriedLootOf(drop.Item));
				}
				else
				{
					CityOrderLog.Done(life.village, CityWorkOrders.Kind.Deliver, drop.Item, before - life.CarriedLootOf(drop.Item));
				}
			}

			/// <summary>
			/// Walks to a chest and opens it
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <param name="chest">The chest</param>
			/// <returns>1 once it has opened it, 0 while it's on its way, -1 when it can't get to it or use it</returns>
			private int Reach(float dt, Container chest)
			{
				if (chest == null || !life.Usable(chest))
				{
					actAt = -1f;
					return(-1);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						actAt = -1f;
						return(-1);
					}
					return(0);
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(0);
				}
				if (Time.time < actAt)
				{
					return(0);
				}
				actAt = -1f;
				return(1);
			}

			/// <summary>
			/// Gives back the city's Deliver orders it still holds, and keeps what's left of a trip of the city's Jarl's to
			/// go on with later (see PauseJarlDelivery)
			/// </summary>
			public override void End()
			{
				foreach (string item in held)
				{
					life.GiveBackOrder(CityWorkOrders.Kind.Deliver, item);
				}
				held.Clear();
				if (IdleTime)
				{
					life.PauseJarlDelivery();
				}
			}
		}
	}
}
