using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	internal partial class VillageLife
	{
		/// <summary>
		/// Counts a city's ledger (see CityLedger) - its chests by whether food is delivered to them, what its loaded
		/// vikings carry, what lies in it, what its quests out are bringing home, the food and meads under way in it, what
		/// it holds back, how much of each foraged plant its chests keep, how much lox meat, or in a harbor seeker and hare meat,
		/// it's short and its food level
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="previous">The ledger it had before, whose food level it keeps while none of its vikings are loaded, or null</param>
		/// <returns>The ledger</returns>
		internal static CityLedger CountLedger(Village village, CityLedger previous)
		{
			CityLedger ledger = new CityLedger { At = NetTime.Now(), Diet = CityFood.DietFor(CityKind.BaseOf(village), previous == null || CityFood.OnFeasts(previous.Diet)) };
			List<Container> chests = VillageChests(village);
			foreach (Container chest in chests)
			{
				Dictionary<string, int> table = (CityDeliveries.IsDestination(CityChests.RoleNameOf(chest)) ? ledger.Delivered : ledger.Stored);
				foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
				{
					if (item.m_dropPrefab != null && !VikingItems.IsCarried(item))
					{
						CityLedger.Add(table, PrefabNames.Of(item.m_dropPrefab), item.m_stack);
					}
				}
			}
			int[] meadsPutAway = new int[CityBrewing.Meads.Length];
			// What's carried as loot or lies about, for the food under way
			Dictionary<string, int> outOfChests = new Dictionary<string, int>();
			foreach (Character character in village.Vikings())
			{
				VillageLife life = ((character != null) ? character.GetComponent<VillageLife>() : null);
				foreach (ItemDrop.ItemData item in CarriedBy(character as Humanoid))
				{
					if (item.m_dropPrefab != null && !VikingItems.IsProp(item))
					{
						string name = PrefabNames.Of(item.m_dropPrefab);
						CityLedger.Add(ledger.Carried, name, item.m_stack);
						int mead = (IsCarriedFor(item, CarryLoot) ? System.Array.IndexOf(CityBrewing.Meads, name) : -1);
						if (mead >= 0)
						{
							meadsPutAway[mead] += item.m_stack;
						}
						if (BringsFood(life, item, name))
						{
							CityLedger.Add(outOfChests, name, item.m_stack);
						}
					}
				}
			}
			foreach (ItemDrop drop in ItemDrop.s_instances)
			{
				if (drop != null && drop.m_nview != null && drop.m_nview.IsValid() && drop.m_itemData.m_dropPrefab != null && !drop.IsPiece() && village.OwnsPiece(drop.transform.position) && village.Contains(drop.transform.position))
				{
					string name = PrefabNames.Of(drop.m_itemData.m_dropPrefab);
					CityLedger.Add(ledger.Lying, name, drop.m_itemData.m_stack);
					// What every viking has given up on getting to isn't coming to a chest, nor is what's in a tombstone until
					// it's taken out
					if (!giveUps.GivenUp(drop.m_nview.GetZDO().m_uid, Time.time))
					{
						CityLedger.Add(outOfChests, name, drop.m_itemData.m_stack);
					}
				}
			}
			foreach (Container grave in LoadedGraves())
			{
				if (grave != null && grave.m_nview != null && grave.m_nview.IsValid() && village.OwnsPiece(grave.transform.position) && village.Contains(grave.transform.position))
				{
					foreach (ItemDrop.ItemData item in GraveContents(grave))
					{
						CityLedger.Add(ledger.Lying, PrefabNames.Of(item.m_dropPrefab), item.m_stack);
					}
				}
			}
			// The feasts count by their servings too, those set out and those yet to be, as the food they are
			CityFeasts.Kind feast = CityFeasts.Of(village);
			int servings = CityFeasts.ServingsIn(CityFeasts.ServingsSetOut(village), ledger.Total(feast.Item));
			CityLedger.Add(ledger.Stored, feast.Served, servings);
			foreach (QuestRecord quest in VillageQuests.ReadAll(village))
			{
				foreach (KeyValuePair<string, int> item in QuestBringsHome(quest))
				{
					CityLedger.Add(ledger.OnTheWay, item.Key, item.Value);
				}
			}
			CityBrewing.CountUnderWay(ledger, CityBrewing.Fermenting(CityBrewing.Fermenters(village)), meadsPutAway, CityBrewing.PerBase());
			CityFood.CountUnderWay(ledger, VillageCooking.FoodOnStations(village), outOfChests);
			foreach (KeyValuePair<string, int> held in LookAtFields(village).Held)
			{
				CityLedger.Add(ledger.HeldBack, held.Key, held.Value);
			}
			if (CityKind.BaseOf(village) == CityKind.Plains)
			{
				CityLedger.Add(ledger.HeldBack, CityFood.Cloudberry, CityChests.BakeryCloudberries);
			}
			CityFood.CountDiets(village, out int dietPCs, out int dietNPCs);
			CountDiet(village, chests, ledger, servings, dietPCs, dietNPCs);
			CityLedger.Add(ledger.HeldBack, CityFood.CookedDeerMeat, CityFood.DeerMeatKept(ledger.Diet, ((previous != null) ? previous.Food : CityFood.Level.Enough), dietPCs));
			string sharedStock = CityFood.SharedStock(CityKind.BaseOf(village));
			if (sharedStock != null)
			{
				CityLedger.Add(ledger.HeldBack, sharedStock, CityFood.SharedStockKept(ledger.Diet, dietPCs));
			}
			foreach (string plant in CityNeeds.Foraged)
			{
				ledger.Kept[plant] = (CityNeeds.Forages(CityKind.BaseOf(village.Zdo), plant) ? CityNeeds.KeptLimit(chests, plant) : 0);
			}
			ledger.Kept[CityNeeds.Wood] = CityNeeds.KeptLimit(chests, CityNeeds.Wood);
			ledger.Kept[SapExtractors.Sap] = CityNeeds.KeptLimit(chests, SapExtractors.Sap);
			ledger.Kept[CityFood.DeerMeat] = CityFood.DeerMeatWanted(ledger.Diet, CityNeeds.KeptLimit(chests, CityFood.DeerMeat), dietPCs);
			ledger.LoxMeatShort = CityFood.LoxMeatShort(chests, CityKind.BaseOf(village));
			foreach (KeyValuePair<string, string> meat in CityFood.Hunted(CityKind.BaseOf(village)))
			{
				ledger.Kept[meat.Key] = CityNeeds.KeptLimit(chests, meat.Key);
			}
			CountOrderNeeds(village, chests, ledger);
			if (ledger.Room.TryGetValue(CityFood.CookedDeerMeat, out int deerRoom))
			{
				ledger.Room[CityFood.CookedDeerMeat] = CityFood.CookedDeerRoom(ledger.Diet, deerRoom, CityLedger.Get(ledger.Stored, CityFood.CookedDeerMeat), dietPCs);
			}
			CountMageFoodRoom(village, chests, ledger);
			bool known = (previous != null && previous.FoodCounted);
			ledger.FoodCounted = CityFood.CountFood(village, chests, ledger.Carried, servings, CityFood.SharedStockHeld(ledger), ledger.Diet, known, (known ? previous.Food : CityFood.Level.Enough), out ledger.Food, out ledger.FoodCount, out ledger.PCFoodLeft);
			if (!ledger.FoodCounted && known)
			{
				ledger.FoodCounted = true;
				ledger.Food = previous.Food;
				ledger.FoodCount = previous.FoodCount;
			}
			return(ledger);
		}

		/// <summary>
		/// Counts how much more of each of its mages' eitr foods a city has room for, for its ledger - what's kept for its
		/// mages, and the porridge a harbor's feasts take (see CityMageFood.Room)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="chests">Its chests</param>
		/// <param name="ledger">The ledger, with the room of each food's chest counted, which is set to the room for it</param>
		private static void CountMageFoodRoom(Village village, List<Container> chests, CityLedger ledger)
		{
			CityKind city = CityKind.BaseOf(village);
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			int mages = village.Mages();
			foreach (string food in CityMageFood.FoodsOf(city))
			{
				if (ledger.Room.TryGetValue(food, out int room))
				{
					int kept = CityMageFood.Kept(food, mages, dayLength, CityFood.BurnTime(food));
					ledger.Room[food] = CityMageFood.Room(room, kept, HeldForMages(food, chests), ((food == CityMageFood.ForFeasts(city)) ? FeastChestShort(food, chests) : 0));
				}
			}
		}

		/// <summary>
		/// Counts how many of a food the chest of a city's mages' eitr food holds
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <param name="chests">The city's chests</param>
		/// <returns>How many, 0 when the chest isn't among them</returns>
		private static int HeldForMages(string food, List<Container> chests)
		{
			Container store = chests.Find((Container chest) => CityChests.RoleNameOf(chest) == CityMageFood.Chest);
			return((store != null) ? CityChests.Held(store, food) : 0);
		}

		/// <summary>
		/// Counts how many of a food a city's chest of feasts lacks
		/// </summary>
		/// <param name="food">The food's prefab name</param>
		/// <param name="chests">The city's chests</param>
		/// <returns>How many, 0 when the chest isn't among them</returns>
		private static int FeastChestShort(string food, List<Container> chests)
		{
			int room = RoleRoom(CityFeasts.Chest, food, chests);
			return((room == int.MaxValue) ? 0 : Mathf.Max(0, room));
		}

		/// <summary>
		/// Checks whether what a viking carries is loot on its way to one of the city's chests or stations, for counting
		/// the food under way - not what it's away on the road with, delivers, sets out on a table or takes out of the city
		/// (see Job.TakesElsewhere and CarriesForTrip). Unbaked food counts wherever it's bound, since a cook takes it to
		/// the ovens
		/// </summary>
		/// <param name="life">The viking's life, or null</param>
		/// <param name="item">The item it carries</param>
		/// <param name="name">The item's prefab name</param>
		/// <returns>True when it is - for a viking another game runs, whenever it's loot no Jarl is delivering</returns>
		private static bool BringsFood(VillageLife life, ItemDrop.ItemData item, string name)
		{
			if (!IsCarriedFor(item, CarryLoot))
			{
				return(false);
			}
			if (life == null || life.nview == null || !life.nview.IsValid() || !life.nview.IsOwner())
			{
				return(life == null || !life.CarriesForTrip(name));
			}
			return(!life.Travelling() && !life.CarriesForTrip(name) && (CityFood.Unbaked.ContainsKey(name) || life.job == null || !life.job.TakesElsewhere(item)));
		}

		/// <summary>
		/// The run of counts calling for each city to change its diet, by its anchor's ZDO (see CountDiet)
		/// </summary>
		private static readonly Dictionary<ZDOID, CityFood.DietCall> dietCalls = new Dictionary<ZDOID, CityFood.DietCall>();

		/// <summary>
		/// Works out the diet a city goes on by its feasts and spice (see CityFood.NextDiet), ahead of anything counted by
		/// the diet - once all of its feasts are loaded and its counts have called for it for a while (see
		/// CityFood.CallFor), so one still loading doesn't pass for one that has run out
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="chests">Its loaded chests</param>
		/// <param name="ledger">The ledger, with its items counted and the diet the city is on, which is set to the
		/// next</param>
		/// <param name="servings">The servings of its feasts, set out or not</param>
		/// <param name="pcs">How many of its vikings are on the PC vikings' diet</param>
		/// <param name="npcs">How many are on the NPC vikings' diet</param>
		private static void CountDiet(Village village, List<Container> chests, CityLedger ledger, int servings, int pcs, int npcs)
		{
			ZDOID city = village.Zdo.m_uid;
			if (!CityFeasts.Loaded(village, chests))
			{
				dietCalls.Remove(city);
				return;
			}
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			string served = CityFeasts.Of(village).Served;
			int perDay = CityFood.Eaten(served, 1f, pcs, npcs, dayLength, CityFood.BurnTime(served), CityFood.DietFor(CityKind.BaseOf(village), true));
			int spice = ledger.Total(CitySpice.For(CityKind.BaseOf(village.Zdo)).Item);
			CityFood.Diet next = ((perDay > 0) ? CityFood.NextDiet(ledger.Diet, servings, spice, perDay) : ledger.Diet);
			if (next == ledger.Diet)
			{
				dietCalls.Remove(city);
				return;
			}
			CityFood.DietCall call = CityFood.CallFor((dietCalls.TryGetValue(city, out CityFood.DietCall before) ? before : (CityFood.DietCall?)null), Time.time);
			dietCalls[city] = call;
			if (!call.Settled)
			{
				return;
			}
			dietCalls.Remove(city);
			ledger.Diet = next;
			string name = (CityFood.OnFeasts(next) ? "feast" : CityFood.NameWithoutFeasts(CityFood.CityOf(next)));
			TestLog.Count("City", "Changes to the " + name + " diet");
			Plugin.Log.LogInfo("City: the city at " + Coords.Of(village.Farm) + " goes on the " + name + " diet, with " + servings + " servings of its feasts, " + perDay + " eaten a day, and " + spice + " spice");
		}

		/// <summary>
		/// Counts what a city's work orders are worked out from (see CityWorkOrders.Plan) for its ledger - the room for
		/// what its cooks make, what its households are short of, the Chef's fetches from the farm, the chests short of
		/// their set count and the fields' spots that need planting
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="chests">Its chests</param>
		/// <param name="ledger">The ledger, filled</param>
		private static void CountOrderNeeds(Village village, List<Container> chests, CityLedger ledger)
		{
			Dictionary<string, Container> byRole = new Dictionary<string, Container>();
			List<KeyValuePair<Container, CityChests.Kept[]>> roled = new List<KeyValuePair<Container, CityChests.Kept[]>>();
			foreach (Container chest in chests)
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				if (keeps == null)
				{
					continue;
				}
				string role = CityChests.RoleNameOf(chest);
				if (!byRole.ContainsKey(role))
				{
					byRole[role] = chest;
				}
				roled.Add(new KeyValuePair<Container, CityChests.Kept[]>(chest, keeps));
			}
			CityKind city = CityKind.BaseOf(village);
			foreach (CityProfessions.Profession maker in CityWorkOrders.Makers)
			{
				foreach (string made in CityWorkOrders.Makes(maker, city))
				{
					int room = SourceRoom(made, chests);
					if (room != int.MaxValue)
					{
						ledger.Room[made] = room;
					}
				}
			}
			CountHouseholdNeeds(village, chests, ledger);
			foreach (CityDeliveries.Fetch fetch in CityDeliveries.Fetches(CityProfessions.Profession.Chef, city))
			{
				ItemDrop.ItemData sample = RoomSample(fetch.Item);
				if (sample == null || !byRole.TryGetValue(fetch.To, out Container to))
				{
					continue;
				}
				int onFarm = 0;
				foreach (Container chest in chests)
				{
					if (System.Array.IndexOf(fetch.From, CityChests.RoleNameOf(chest)) >= 0)
					{
						onFarm += CityChests.Held(chest, fetch.Item);
					}
				}
				ledger.FetchRoom[fetch.Item] = CityChests.RoomIn(CityChests.KeepsOf(to), to, sample);
				ledger.FarmSpare[fetch.Item] = FarmSpare(onFarm, FieldHeld(village, fetch.Item), CityLedger.Get(ledger.Carried, fetch.Item));
			}
			int stockShort = 0;
			int stockSpare = 0;
			foreach (KeyValuePair<Container, CityChests.Kept[]> chest in roled)
			{
				int held = CityChests.Held(chest.Key, CityFood.LoxMeat);
				stockShort += System.Math.Max(0, CityChests.CountShort(chest.Value, CityFood.LoxMeat, held));
				stockSpare += (CityChests.StoreOf(chest.Value, CityFood.LoxMeat) ? held : 0);
			}
			if (stockShort > 0)
			{
				ledger.StockShort[CityFood.LoxMeat] = stockShort;
				ledger.StockSpare[CityFood.LoxMeat] = stockSpare;
			}
			FieldLook fields = LookAtFields(village);
			ledger.FieldWork = fields.Empty.Count + ((fields.Other != null) ? fields.Other.Count : 0);
		}

		/// <summary>
		/// Counts what a city's households are short of for its ledger - for each item delivered to them, how many fewer
		/// the chests of each building it's delivered to hold than 3 days of it for those who live there (see
		/// CityDeliveries.Target), up to their room for it, how many of those buildings hold none, and how many the
		/// chests it's delivered from hold past what they keep back (see CityDeliveries.KeptBack)
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="chests">Its chests</param>
		/// <param name="ledger">The ledger, filled</param>
		private static void CountHouseholdNeeds(Village village, List<Container> chests, CityLedger ledger)
		{
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			CityKind city = CityKind.BaseOf(village);
			List<Container> destinations = chests.FindAll((Container chest) => CityDeliveries.IsDestination(CityChests.RoleNameOf(chest)));
			List<Character> vikings = village.Vikings();
			foreach (VillagePaths.House house in village.Houses)
			{
				List<Container> inHouse = destinations.FindAll((Container chest) => Village.InHouse(house, chest.transform.position, DeliveryHousePadding));
				if (inHouse.Count == 0)
				{
					continue;
				}
				int pcs = 0;
				int npcs = 0;
				int dvergr = 0;
				foreach (Character viking in vikings)
				{
					ZNetView view = viking.m_nview;
					if (view == null || !view.IsValid() || Utils.DistanceXZ(view.GetZDO().GetVec3(Village.HomeKey, UnityEngine.Vector3.zero), house.Center) > CityHomes.Match)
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
				foreach (string item in CityDeliveries.Sources.Keys)
				{
					CityProfessions.Profession deliverer = CityWorkOrders.Deliverer(item);
					if (System.Array.IndexOf(CityDeliveries.Delivers(deliverer, city), item) < 0)
					{
						continue;
					}
					List<Container> takers = inHouse.FindAll((Container chest) => CityDeliveries.DeliversTo(deliverer, CityChests.RoleNameOf(chest)));
					ItemDrop.ItemData sample = RoomSample(item);
					if (takers.Count == 0 || sample == null)
					{
						continue;
					}
					int target = CityDeliveries.Target(item, pcs, npcs, dayLength, (CityFood.DietFood(item) ? CityFood.BurnTime(item) : 0f), ledger.Diet, dvergr);
					int held = 0;
					foreach (Container chest in inHouse)
					{
						held += CityChests.Held(chest, item);
					}
					int room = 0;
					foreach (Container chest in takers)
					{
						room += CityChests.RoomIn(CityChests.KeepsOf(chest), chest, sample);
					}
					int shortBy = System.Math.Min(target - held, room);
					if (shortBy <= 0)
					{
						continue;
					}
					CityLedger.Add(ledger.Short, item, shortBy);
					CityLedger.Add(ledger.Out, item, ((held == 0) ? 1 : 0));
				}
			}
			foreach (KeyValuePair<string, string> source in CityDeliveries.Sources)
			{
				int held = 0;
				foreach (Container chest in chests)
				{
					if (CityChests.RoleNameOf(chest) == source.Value)
					{
						held += CityChests.Held(chest, source.Key);
					}
				}
				int spare = held - CityDeliveries.KeptBack(ledger, source.Key);
				if (spare > 0)
				{
					ledger.AtSource[source.Key] = spare;
				}
			}
		}

		/// <summary>
		/// Claims the city's work order of a kind for an item for the viking (see CityOrderClaims), or renews its claim -
		/// always given outside a city
		/// </summary>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when the viking holds it, false when the city has no such order, another viking holds it or the
		/// anchor's game hasn't answered yet</returns>
		private bool ClaimOrder(CityWorkOrders.Kind kind, string item)
		{
			if (village == null || !village.IsCity())
			{
				return(true);
			}
			CityWorkOrders.Order order = CityWorkOrders.Find(CityWorkOrders.Of(village), kind, item);
			if (order == null)
			{
				TestLog.Count("City runs found with no order open, by order", kind + ":" + item);
				return(false);
			}
			if (!CityOrderClaims.TryClaim(village, order, nview.GetZDO().m_uid))
			{
				TestLog.Count("City order claims not held, by order", order.Key());
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Gives back the viking's claim on the city's work order of a kind for an item as its run ends (see
		/// CityOrderClaims.GiveBack)
		/// </summary>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The item's prefab name</param>
		private void GiveBackOrder(CityWorkOrders.Kind kind, string item)
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid())
			{
				return;
			}
			CityOrderClaims.GiveBack(village, new CityWorkOrders.Order { Kind = kind, Item = item }.Key(), nview.GetZDO().m_uid);
		}

		/// <summary>
		/// How often a viking on a run renews its claim on the city's order for it, in seconds - well inside the half of
		/// CityOrderClaims.ClaimSeconds past which a claim is renewed
		/// </summary>
		private const float OrderRenewInterval = 10f;

		/// <summary>
		/// Renews the viking's claim on the city's work order of a kind for an item while its run goes on (see
		/// CityOrderClaims.Renew), counting for the test log a claim another viking took after it ran out
		/// </summary>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The item's prefab name</param>
		private void RenewOrder(CityWorkOrders.Kind kind, string item)
		{
			if (!HoldOrder(kind, item))
			{
				TestLog.Count("City order claims lost partway through a run, by order", kind + ":" + item);
			}
		}

		/// <summary>
		/// Claims the city's work order of a kind for an item for the viking by its key, or renews its claim (see
		/// CityOrderClaims.Renew) - whether or not the order is open now, so a run can go by a claim on an order the
		/// ledger hasn't counted yet - always given outside a city
		/// </summary>
		/// <param name="kind">The order's kind</param>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when the viking holds it, false while another viking does or the anchor's game hasn't answered
		/// yet</returns>
		private bool HoldOrder(CityWorkOrders.Kind kind, string item)
		{
			if (village == null || !village.IsCity() || nview == null || !nview.IsValid())
			{
				return(true);
			}
			return(CityOrderClaims.Renew(village, new CityWorkOrders.Order { Kind = kind, Item = item }.Key(), nview.GetZDO().m_uid));
		}

		/// <summary>
		/// Describes for the log who holds the claim on one of the city's work orders - named, with their job when this
		/// game runs them
		/// </summary>
		/// <param name="order">The order</param>
		/// <returns>Like " claimed by Jane (job: Delivering (14 OnionSoup, 4 chests left))", or "" when no claim on it is
		/// running</returns>
		private string DescribeOrderClaim(CityWorkOrders.Order order)
		{
			ZDOID holder = CityOrderClaims.Holder(CityOrderClaims.Of(village.Zdo), order.Key(), NetTime.Now());
			if (holder == ZDOID.None)
			{
				return("");
			}
			foreach (VillageLife life in All)
			{
				if (life != null && life.nview != null && life.nview.IsValid() && life.nview.GetZDO().m_uid == holder)
				{
					return(" claimed by " + TestLog.Name(life.humanoid) + " (" + life.LogJob() + ")");
				}
			}
			ZDO zdo = ZDOMan.instance.GetZDO(holder);
			return(" claimed by " + ((zdo != null) ? TestLog.Name(zdo) : holder.ToString()) + " (not run by this game)");
		}

		/// <summary>
		/// The inventories saved on the ZDOs of the vikings other games run, as CarriedBy last read them, by ZDO, with the
		/// ZDO's revision then
		/// </summary>
		private static readonly Dictionary<ZDOID, KeyValuePair<uint, List<ItemDrop.ItemData>>> savedCarried = new Dictionary<ZDOID, KeyValuePair<uint, List<ItemDrop.ItemData>>>();

		/// <summary>
		/// Lists what a viking carries - from its inventory when this game runs it, or else from the inventory its ZDO
		/// holds (see VikingCore.InventoryKey), read again only once the ZDO has changed
		/// </summary>
		/// <param name="humanoid">The viking, or null</param>
		/// <returns>Its items, only read, empty when there's none or its saved inventory can't be read</returns>
		private static List<ItemDrop.ItemData> CarriedBy(Humanoid humanoid)
		{
			ZNetView view = ((humanoid != null) ? humanoid.m_nview : null);
			if (view == null || !view.IsValid() || humanoid.IsDead())
			{
				return(new List<ItemDrop.ItemData>());
			}
			if (view.IsOwner())
			{
				return(humanoid.GetInventory().GetAllItems());
			}
			ZDO zdo = view.GetZDO();
			if (savedCarried.TryGetValue(zdo.m_uid, out KeyValuePair<uint, List<ItemDrop.ItemData>> saved) && saved.Key == zdo.DataRevision)
			{
				return(saved.Value);
			}
			VikingData data = VikingData.FromBytes(zdo.GetByteArray(VikingCore.DataKey));
			byte[] bytes = zdo.GetByteArray(VikingCore.InventoryKey);
			List<ItemDrop.ItemData> items = new List<ItemDrop.ItemData>();
			if (data != null && bytes != null)
			{
				Inventory inventory = new Inventory("", null, data.Width, data.Height);
				inventory.Load(new ZPackage(bytes));
				items = inventory.GetAllItems();
			}
			savedCarried[zdo.m_uid] = new KeyValuePair<uint, List<ItemDrop.ItemData>>(zdo.DataRevision, items);
			return(items);
		}

		/// <summary>
		/// Forgets the inventories CarriedBy read and the diet changes under way as the world is left
		/// </summary>
		internal static void ForgetLedgerCarried()
		{
			savedCarried.Clear();
			dietCalls.Clear();
		}

		/// <summary>
		/// Lists what a quest out is bringing home to its village - once it has set out, what its vikings and the cart
		/// bring home (see MemberPlan), and before that, what it's for and what a trip to a trader buys
		/// </summary>
		/// <param name="quest">The quest</param>
		/// <returns>Each item's prefab name and how many, an item listed as often as it comes</returns>
		internal static List<KeyValuePair<string, int>> QuestBringsHome(QuestRecord quest)
		{
			List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>();
			if (quest.Plans.Count > 0)
			{
				foreach (MemberPlan plan in quest.Plans)
				{
					items.AddRange(plan.Loot);
					items.AddRange(plan.CartLoot);
				}
				return(items);
			}
			if (quest.Item.Length > 0 && quest.Amount > 0)
			{
				items.Add(new KeyValuePair<string, int>(quest.Item, quest.Amount));
			}
			foreach (KeyValuePair<string, int> buy in quest.Buys)
			{
				if (buy.Key != ResourceBook.WiderPockets && buy.Key != ResourceBook.DeeperPockets)
				{
					items.Add(buy);
				}
			}
			return(items);
		}
	}
}
