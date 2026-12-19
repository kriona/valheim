using System.Collections.Generic;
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
		/// Deliver order, see CityWorkOrders). One trip takes each item from the nearest chest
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
			string[] items = CityDeliveries.Delivers(profession);
			if (items.Length == 0)
			{
				return(null);
			}
			bool window = (CitySchedule.UntilPartEndNow(zdo) <= CityDeliveries.Window);
			if (!window && Time.time < nextDeliveryLook)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			List<CityWorkOrders.Order> orders = CityWorkOrders.Of(village);
			List<string> going = new List<string>();
			bool urgent = false;
			foreach (string item in items)
			{
				ItemDrop.ItemData sample = RoomSample(item);
				CityWorkOrders.Order order = CityWorkOrders.Find(orders, CityWorkOrders.Kind.Deliver, item);
				bool outOfIt = (order != null && order.Urgent);
				if (window || outOfIt || (sample != null && SourceFilled(SourceRoom(item, chests), sample.m_shared.m_maxStackSize)))
				{
					going.Add(item);
					urgent |= outOfIt;
				}
			}
			List<DeliveryStop> pickups = new List<DeliveryStop>();
			List<DeliveryStop> drops = ((going.Count > 0) ? PlanDeliveries(profession, going, chests, pickups) : new List<DeliveryStop>());
			if (drops.Count == 0)
			{
				if (!window)
				{
					nextDeliveryLook = Time.time + DeliveryLookInterval;
				}
				return(null);
			}
			foreach (DeliveryStop drop in drops)
			{
				ClaimWork(drop.Chest.m_nview.GetZDO().m_uid);
			}
			TestLog.Count("Delivery trips, by why", (window ? "end of work" : (urgent ? "a household out of it" : "a chest it's delivered from full")));
			return(new DeliverJob(this, pickups, drops));
		}

		/// <summary>
		/// Works out one trip's deliveries of the items a deliverer delivers (see FindDeliveryWork) - the chests it takes
		/// each from and how many, and the chests it delivers each to and how many
		/// </summary>
		/// <param name="profession">The deliverer's profession</param>
		/// <param name="items">The items going out, their prefabs</param>
		/// <param name="chests">The city's chests the viking may use</param>
		/// <param name="pickups">Given the chests it takes the items from and how many of each</param>
		/// <returns>The chests it delivers to and how many of each item, none when nothing is short or it can carry
		/// nothing</returns>
		private List<DeliveryStop> PlanDeliveries(CityProfessions.Profession profession, List<string> items, List<Container> chests, List<DeliveryStop> pickups)
		{
			List<DeliveryStop> drops = new List<DeliveryStop>();
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			List<Container> destinations = chests.FindAll((Container chest) => CityDeliveries.DeliversTo(profession, CityChests.RoleNameOf(chest)) && !Avoided(chest.m_nview.GetZDO().m_uid) && !ClaimedByOther(chest.m_nview.GetZDO().m_uid));
			Vector3 here = transform.position;
			destinations.Sort((Container a, Container b) => Vector3.Distance(a.transform.position, here).CompareTo(Vector3.Distance(b.transform.position, here)));
			Dictionary<Container, Vector2Int> residents = new Dictionary<Container, Vector2Int>();
			Inventory inventory = humanoid.GetInventory();
			float weightLeft = body.GetMaxCarryWeight() - inventory.GetTotalWeight();
			int slotsLeft = inventory.m_width * inventory.m_height - inventory.m_inventory.Count;
			foreach (string item in items)
			{
				int keptBack = CityDeliveries.KeptBack(item);
				Container from = Nearest(chests.FindAll((Container chest) => CityChests.RoleNameOf(chest) == CityDeliveries.Sources[item] && CityChests.Held(chest, item) > keptBack && !Avoided(chest.m_nview.GetZDO().m_uid)));
				ItemDrop.ItemData sample = ((from != null) ? from.GetInventory().GetAllItems().Find((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == item) : null);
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
					if (!residents.TryGetValue(to, out Vector2Int living))
					{
						Residents(to.transform.position, out int pcs, out int npcs);
						living = new Vector2Int(pcs, npcs);
						residents[to] = living;
					}
					int shortBy = CityDeliveries.Target(item, living.x, living.y, dayLength, burnTime) - HeldInBuilding(chests, to, item) - PlannedInBuilding(drops, to, item);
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
			return(drops);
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
			VillagePaths.House home = default;
			bool inHouse = false;
			foreach (VillagePaths.House house in village.Houses)
			{
				if (Village.InHouse(house, to.transform.position, DeliveryHousePadding))
				{
					home = house;
					inHouse = true;
					break;
				}
			}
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
		/// Finds something for a city's Chef to fetch from the farm (see CityDeliveries.Fetches) - onions or lox meat for
		/// the Cookhouse's chest of it while it has room, from the Farmhouse's chests holding some, as much as it takes,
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
			CityDeliveries.Fetch[] fetches = CityDeliveries.Fetches(CityProfessions.Of(nview.GetZDO()));
			if (fetches.Length == 0)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			foreach (CityDeliveries.Fetch fetch in fetches)
			{
				Container to = chests.Find((Container chest) => CityChests.RoleNameOf(chest) == fetch.To);
				if (to == null || Avoided(to.m_nview.GetZDO().m_uid) || ClaimedByOther(to.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				Container from = Nearest(chests.FindAll((Container chest) => System.Array.IndexOf(fetch.From, CityChests.RoleNameOf(chest)) >= 0 && CityChests.Held(chest, fetch.Item) > 0 && !Avoided(chest.m_nview.GetZDO().m_uid)));
				ItemDrop.ItemData sample = ((from != null) ? from.GetInventory().GetAllItems().Find((ItemDrop.ItemData item) => item.m_dropPrefab != null && item.m_dropPrefab.name == fetch.Item) : null);
				int room = ((sample != null) ? CityChests.RoomIn(CityChests.KeepsOf(to), to, sample) : 0);
				if (room <= 0 || (shortOnly && !FetchShort(CityChests.Held(to, fetch.Item), sample.m_shared.m_maxStackSize)))
				{
					continue;
				}
				int take = Mathf.Min(room, FarmSpare(chests, fetch));
				if (take <= 0)
				{
					TestLog.Count("Farm fetches left for the planting, by item", fetch.Item);
					continue;
				}
				if (!ClaimOrder(CityWorkOrders.Kind.Fetch, fetch.Item) || !ClaimWork(to.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				return(new SortChestsJob(this, from, to, fetch.Item, take, ChestRun.Fetch));
			}
			return(null);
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
		/// Counts the vikings who live in the city's building a point is in - those whose home it is
		/// </summary>
		/// <param name="point">The point, like a chest's</param>
		/// <param name="pcs">Set to how many PC vikings live there</param>
		/// <param name="npcs">Set to how many NPC vikings live there</param>
		private void Residents(Vector3 point, out int pcs, out int npcs)
		{
			pcs = 0;
			npcs = 0;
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
					if (VikingCore.IsNPCViking(viking))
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
		/// A city's Chef, Baker or Brewer delivering food and mead (see FindDeliveryWork) - walking to each chest the
		/// items are kept in and taking what the trip delivers, then to the nearest chest left that it delivers to and
		/// putting in what that chest gets, and on to the next. What it carries is carried as loot, so what's left when
		/// the job ends, early or with a chest out of reach, is still put away in a chest that keeps it
		/// </summary>
		private class DeliverJob : Job
		{
			private readonly List<DeliveryStop> pickups;
			private readonly List<DeliveryStop> drops;
			private int pickup;
			private int current = -1;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job, with the chests it delivers to already claimed
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="takes">The chests it takes the items from, and how many of each</param>
			/// <param name="gives">The chests it delivers to, and how many of each item</param>
			public DeliverJob(VillageLife owner, List<DeliveryStop> takes, List<DeliveryStop> gives) : base(owner)
			{
				pickups = takes;
				drops = gives;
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
				return("Delivering (" + string.Join(", ", items) + ", " + drops.Count + ((drops.Count == 1) ? " chest" : " chests") + " left)");
			}

			/// <summary>
			/// Takes the items from the chests they're kept in, then puts them in the chests it delivers to, the nearest
			/// first
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once every chest has had its delivery, or it has nothing left to deliver</returns>
			public override bool Tick(float dt)
			{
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
				return(false);
			}

			/// <summary>
			/// Finds the nearest chest left to deliver to with something the viking still carries for it
			/// </summary>
			/// <returns>Its index among the deliveries, or -1 when there's none</returns>
			private int NextDrop()
			{
				int nearest = -1;
				float nearestDistance = float.MaxValue;
				for (int i = 0; i < drops.Count; i++)
				{
					DeliveryStop drop = drops[i];
					if (drop.Chest == null || life.CarriedLootOf(drop.Item) <= 0)
					{
						continue;
					}
					float distance = Vector3.Distance(drop.Chest.transform.position, life.transform.position);
					if (distance < nearestDistance)
					{
						nearest = i;
						nearestDistance = distance;
					}
				}
				return(nearest);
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
					life.PutLoot(drop.Chest, loot, left);
				}
				TestLog.Count("Delivering", drop.Item, before - life.CarriedLootOf(drop.Item));
				CityOrderLog.Done(life.village, CityWorkOrders.Kind.Deliver, drop.Item, before - life.CarriedLootOf(drop.Item));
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
			/// Lets go of the chests it claimed
			/// </summary>
			public override void End()
			{
				life.ReleaseWork();
			}
		}
	}
}
