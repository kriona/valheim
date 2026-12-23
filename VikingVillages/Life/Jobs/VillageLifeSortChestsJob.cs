using System.Collections.Generic;
using Kriona.Shared;
using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The Maintenance Worker's Sort the Chests, stocking the shops' wood with the Woodcutters, and the Farmers taking in
	/// the livestock's pelts and trophies (see SortChestsJob)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Lists the city's chests with roles the viking may use, leaving out those it's leaving alone after a miss
		/// </summary>
		/// <returns>Each chest with what it keeps (see CityChests.KeepsOf)</returns>
		private List<KeyValuePair<Container, CityChests.Kept[]>> RoledChests()
		{
			List<KeyValuePair<Container, CityChests.Kept[]>> roled = new List<KeyValuePair<Container, CityChests.Kept[]>>();
			foreach (Container chest in UsableChests())
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				if (keeps != null && !Avoided(chest.m_nview.GetZDO().m_uid))
				{
					roled.Add(new KeyValuePair<Container, CityChests.Kept[]>(chest, keeps));
				}
			}
			return(roled);
		}

		/// <summary>
		/// Finds lox meat for the Maintenance Worker to carry to the Bakery's chest of it below the count it keeps, for
		/// the Baker's pies, fetched from the Cookhouse (see FindStockWork) - ahead of delivering for the cooks, so the
		/// deliveries don't hold up the Baker's pies, and ahead of the loot while the Bakery holds less than a batch of
		/// pies' worth (see CityChests.StockUrgent)
		/// </summary>
		/// <param name="urgentOnly">True to stock it only while the Bakery holds less than CityChests.BakeryLoxMeatUrgent</param>
		/// <returns>The job, or null when the Bakery has its lox meat or no chest has any to spare</returns>
		private Job FindBakeryStockWork(bool urgentOnly)
		{
			if (village == null || !village.IsCity() || !StockOrderOpenToUs(CityFood.LoxMeat, urgentOnly))
			{
				return(null);
			}
			return(FindStockWork(RoledChests(), CityFood.LoxMeat, urgentOnly));
		}

		/// <summary>
		/// Checks whether the city's Stock order for an item is open and not claimed by another viking - a stock run needs
		/// it (see ClaimOrder), so the chests are only counted while it is. The look after the urgent one notes a run
		/// passed over while another viking holds it (see NoteStockSkip)
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="urgentOnly">True for the urgent look, which notes nothing</param>
		/// <returns>True when the viking may claim it</returns>
		private bool StockOrderOpenToUs(string item, bool urgentOnly)
		{
			CityWorkOrders.Order order = CityWorkOrders.Find(CityWorkOrders.Of(village), CityWorkOrders.Kind.Stock, item);
			if (order == null)
			{
				return(false);
			}
			if (CityOrderClaims.ClaimedByOther(village, order, nview.GetZDO().m_uid))
			{
				if (!urgentOnly)
				{
					NoteStockSkip(item, "another viking holds the city's Stock order for it, or the city's game hasn't answered its claim yet");
				}
				return(false);
			}
			return(true);
		}

		/// <summary>
		/// Finds a city chest for the Maintenance Worker to carry something out of - wood for a shop's wood chest below
		/// the most it keeps, fetched from the Storage Hall, or something in a chest it doesn't belong in, or only passes
		/// through, carried to the nearest chest that keeps it with room for it (see CityChests), leaving the livestock's
		/// drops in the Farmhouse's chests to the Farmers (see IsFarmDrop). Something whose chest is full stays where it is
		/// until there's room. The Bakery's lox meat is stocked ahead of this (see FindBakeryStockWork)
		/// </summary>
		/// <param name="urgentOnly">True to find only wood for a shop's chest below CityChests.WoodUrgent</param>
		/// <returns>The job, or null when every chest holds only its own things and the shops have their wood</returns>
		private Job FindSortWork(bool urgentOnly)
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			List<KeyValuePair<Container, CityChests.Kept[]>> roled = RoledChests();
			Job wood = FindShopWoodWork(roled, urgentOnly);
			if (wood != null || urgentOnly)
			{
				return(wood);
			}
			foreach (KeyValuePair<Container, CityChests.Kept[]> source in roled)
			{
				string role = CityChests.RoleNameOf(source.Key);
				foreach (ItemDrop.ItemData item in source.Key.GetInventory().GetAllItems())
				{
					if (VikingItems.IsCarried(item) || IsFarmDrop(role, item) || !CityChests.Misplaced(source.Value, CityChests.FactsOf(item)))
					{
						continue;
					}
					Container to = SortTarget(roled, source.Key, item, out int room);
					if (to != null && ClaimWork(source.Key.m_nview.GetZDO().m_uid))
					{
						return(new SortChestsJob(this, source.Key, to, item.m_dropPrefab.name, Mathf.Min(item.m_stack, room), ChestRun.Sort));
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// How long before the end of a Farmer's shift they take what the livestock drops to the chests that keep it, in
		/// hours
		/// </summary>
		private const float FarmDropsWindow = 1f;

		/// <summary>
		/// Finds what the livestock drops other than meat - the lox pelts and trophies passing through the Farmhouse's
		/// chests - for a city's Farmer to take to the chests that keep it, the Storage Hall's trophies and the Smith's
		/// pelts, in the last FarmDropsWindow hours of their shift. The lox meat is left for the Chef to fetch (see
		/// FindFetchWork)
		/// </summary>
		/// <returns>The job, or null outside that time or with nothing to take</returns>
		private Job FindFarmDropsWork()
		{
			if (village == null || !village.IsCity() || CitySchedule.UntilPartEndNow(nview.GetZDO()) > FarmDropsWindow)
			{
				return(null);
			}
			List<KeyValuePair<Container, CityChests.Kept[]>> roled = new List<KeyValuePair<Container, CityChests.Kept[]>>();
			foreach (Container chest in UsableChests())
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				if (keeps != null && !Avoided(chest.m_nview.GetZDO().m_uid))
				{
					roled.Add(new KeyValuePair<Container, CityChests.Kept[]>(chest, keeps));
				}
			}
			foreach (KeyValuePair<Container, CityChests.Kept[]> source in roled)
			{
				string role = CityChests.RoleNameOf(source.Key);
				if (HeldByOther(source.Key.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				foreach (ItemDrop.ItemData item in source.Key.GetInventory().GetAllItems())
				{
					if (VikingItems.IsCarried(item) || !IsFarmDrop(role, item) || !CityChests.Misplaced(source.Value, CityChests.FactsOf(item)))
					{
						continue;
					}
					Container to = SortTarget(roled, source.Key, item, out int room);
					if (to != null && ClaimWork(source.Key.m_nview.GetZDO().m_uid))
					{
						return(new SortChestsJob(this, source.Key, to, item.m_dropPrefab.name, Mathf.Min(item.m_stack, room), ChestRun.FarmDrops));
					}
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether an item in a chest is what the livestock drops other than meat, left in the Farmhouse's chests
		/// for the Farmers to take in at the end of their shift (see FindFarmDropsWork) rather than the Maintenance
		/// Worker sorting it
		/// </summary>
		/// <param name="role">The chest's role's name (see CityChests.RoleName), or null for one with no role</param>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private static bool IsFarmDrop(string role, ItemDrop.ItemData item)
		{
			return(role != null && role.StartsWith(CityDesigns.FarmhouseName + ":") && item.m_dropPrefab != null && item.m_dropPrefab.name != CityFood.LoxMeat);
		}

		/// <summary>
		/// The least wood a shop's wood chest is short of that a Woodcutter carries it some for - a stack, so the bit of
		/// wood a shop's fire burns doesn't have them walking back and forth all day
		/// </summary>
		private const int WoodcutterShopRun = 50;

		/// <summary>
		/// Finds wood for a city's Woodcutter to carry from the Storage Hall to a shop's wood chest short of
		/// WoodcutterShopRun or more, beside the Maintenance Worker, who tops them up (see FindSortWork). It's their own
		/// work, so they take up another profession for the day only while there's none (see FindDayWork)
		/// </summary>
		/// <returns>The job, or null when no shop is short enough or the Storage Hall has no wood</returns>
		private Job FindWoodcutterShopWork()
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			return(FindShopWoodWork(RoledChests(), false, WoodcutterShopRun));
		}

		/// <summary>
		/// Finds wood for a shop's wood chest short of what it keeps, the emptiest first, from a chest the shops' wood is
		/// fetched from that holds some
		/// </summary>
		/// <param name="roled">The city's chests with roles the viking may use</param>
		/// <param name="urgentOnly">True to stock only a chest below CityChests.WoodUrgent</param>
		/// <param name="least">The least a chest is short of to be stocked</param>
		/// <returns>The job, or null</returns>
		private Job FindShopWoodWork(List<KeyValuePair<Container, CityChests.Kept[]>> roled, bool urgentOnly, int least = 1)
		{
			Container emptiest = null;
			int emptiestHeld = int.MaxValue;
			int wanted = 0;
			foreach (KeyValuePair<Container, CityChests.Kept[]> shop in roled)
			{
				int held = CityChests.Held(shop.Key, "Wood");
				int shortBy = CityChests.WoodShort(shop.Value, held, out bool urgent);
				if (shortBy >= least && (urgent || !urgentOnly) && held < emptiestHeld && !HeldByOther(shop.Key.m_nview.GetZDO().m_uid))
				{
					emptiest = shop.Key;
					emptiestHeld = held;
					wanted = shortBy;
				}
			}
			if (emptiest == null)
			{
				return(null);
			}
			Container store = Nearest(roled.FindAll((KeyValuePair<Container, CityChests.Kept[]> chest) => CityChests.WoodStore(chest.Value) && CityChests.Held(chest.Key, "Wood") > 0).ConvertAll((KeyValuePair<Container, CityChests.Kept[]> chest) => chest.Key));
			if (store == null || !ClaimWork(emptiest.m_nview.GetZDO().m_uid))
			{
				return(null);
			}
			return(new SortChestsJob(this, store, emptiest, "Wood", wanted, ChestRun.ShopWood));
		}

		/// <summary>
		/// Finds an item for a chest keeping a set count of it short of that count - the Bakery's lox meat for the Baker's
		/// pies - the emptiest first, from the nearest chest that keeps it for good and holds some (see
		/// CityChests.StoreOf), like the Cookhouse's lox meat chest, once the viking holds the city's Stock order for it
		/// (see ClaimOrder). There's one Stock order an item, so holding it keeps any other viking from the same run,
		/// whatever else claims the chest, like a delivery dropping food there
		/// </summary>
		/// <param name="roled">The city's chests with roles the viking may use</param>
		/// <param name="item">The item's prefab name</param>
		/// <param name="urgentOnly">True to stock only a chest holding so little that it's urgent (see CityChests.StockUrgent)</param>
		/// <returns>The job, or null when every such chest has its count or no chest has any to spare</returns>
		private Job FindStockWork(List<KeyValuePair<Container, CityChests.Kept[]>> roled, string item, bool urgentOnly)
		{
			Container emptiest = null;
			int emptiestHeld = int.MaxValue;
			int wanted = 0;
			foreach (KeyValuePair<Container, CityChests.Kept[]> chest in roled)
			{
				int held = CityChests.Held(chest.Key, item);
				int shortBy = CityChests.CountShort(chest.Value, item, held);
				if (shortBy > 0 && held < emptiestHeld && (!urgentOnly || CityChests.StockUrgent(item, held)))
				{
					emptiest = chest.Key;
					emptiestHeld = held;
					wanted = shortBy;
				}
			}
			if (emptiest == null)
			{
				// With the city's Stock order open (see StockOrderOpenToUs) and no short chest among those it may use, the
				// short one is one it may not use - noted by the look after the urgent one, which covers it
				if (!urgentOnly)
				{
					NoteStockSkip(item, "the chest it stocks isn't among those it may use - not loaded, open by another viking or left alone after a miss");
				}
				return(null);
			}
			Container store = Nearest(roled.FindAll((KeyValuePair<Container, CityChests.Kept[]> chest) => CityChests.StoreOf(chest.Value, item) && CityChests.Held(chest.Key, item) > 0).ConvertAll((KeyValuePair<Container, CityChests.Kept[]> chest) => chest.Key));
			if (store == null)
			{
				NoteStockSkip(item, "none of the chests that keep it for good it may use holds any");
				return(null);
			}
			if (!ClaimOrder(CityWorkOrders.Kind.Stock, item))
			{
				NoteStockSkip(item, ((CityWorkOrders.Find(CityWorkOrders.Of(village), CityWorkOrders.Kind.Stock, item) == null) ? "the city has no Stock order for it open" : "another viking holds the city's Stock order for it, or the city's game hasn't answered its claim yet"));
				return(null);
			}
			return(new SortChestsJob(this, store, emptiest, item, wanted, ChestRun.Stock));
		}

		/// <summary>
		/// For the log, why each stock run the viking passed over was last written and the game hour it was, by the item
		/// (see NoteStockSkip)
		/// </summary>
		private readonly Dictionary<string, KeyValuePair<string, int>> stockSkips = new Dictionary<string, KeyValuePair<string, int>>();

		/// <summary>
		/// In a test run or debug mode, counts a stock run the viking passed over, by the item and why, and writes it -
		/// once a game hour for each item, or as soon as why changes - with what each chest keeping a count of it and each
		/// chest that keeps it for good holds, those the viking may not use marked, and the city's Stock order for it with
		/// who holds its claim. Its callers have found a chest below its count, or the city's Stock order open, which the
		/// ledger opens only for one. Nothing is written while every such chest has its count
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="why">Why it passed it over</param>
		private void NoteStockSkip(string item, string why)
		{
			if ((!TestLog.On && !Player.m_debugMode) || village == null || EnvMan.instance == null)
			{
				return;
			}
			TestLog.Count("Stock runs passed over, by item and why", item + ": " + why);
			int hour = EnvMan.instance.GetDay() * 24 + Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * 24f);
			if (stockSkips.TryGetValue(item, out KeyValuePair<string, int> last) && last.Key == why && last.Value == hour)
			{
				return;
			}
			List<Container> usable = UsableChests();
			List<string> kept = new List<string>();
			List<string> stores = new List<string>();
			foreach (Container chest in VillageChests(village))
			{
				CityChests.Kept[] keeps = CityChests.KeepsOf(chest);
				if (keeps == null)
				{
					continue;
				}
				int held = CityChests.Held(chest, item);
				int shortBy = CityChests.CountShort(keeps, item, held);
				string mark = (usable.Contains(chest) ? "" : " (not one it may use)");
				if (shortBy > 0)
				{
					kept.Add(CityChests.RoleNameOf(chest) + " at " + Coords.Of(chest.transform.position) + " " + held + " of " + (held + shortBy) + mark);
				}
				else if (CityChests.StoreOf(keeps, item))
				{
					stores.Add(CityChests.RoleNameOf(chest) + " at " + Coords.Of(chest.transform.position) + " " + held + mark);
				}
			}
			if (kept.Count == 0)
			{
				return;
			}
			stockSkips[item] = new KeyValuePair<string, int>(why, hour);
			CityWorkOrders.Order order = CityWorkOrders.Find(CityWorkOrders.Of(village), CityWorkOrders.Kind.Stock, item);
			string storesText = ((stores.Count > 0) ? string.Join(", ", stores) : "none loaded");
			string orderText = ((order != null) ? "open for " + order.Amount + DescribeOrderClaim(order) : "not open");
			Plugin.Log.LogInfo("Stock: " + TestLog.Name(humanoid) + " (" + LogJobName() + ") takes no stock run of " + item + " - " + why + "; short of it: " + string.Join(", ", kept) + "; the chests that keep it for good: " + storesText + "; the city's Stock order for it " + orderText);
		}

		/// <summary>
		/// Finds the chest a misplaced item goes to - the nearest other chest with a role that keeps it for good, rather
		/// than only on its way, and has room for some of it
		/// </summary>
		/// <param name="roled">The city's chests with roles the viking may use</param>
		/// <param name="from">The chest it's in</param>
		/// <param name="item">The item</param>
		/// <param name="room">Set to how many of it the chest takes</param>
		/// <returns>The chest, or null when none has room</returns>
		private Container SortTarget(List<KeyValuePair<Container, CityChests.Kept[]>> roled, Container from, ItemDrop.ItemData item, out int room)
		{
			room = 0;
			Container best = null;
			float bestDistance = float.MaxValue;
			CityChests.Facts facts = CityChests.FactsOf(item);
			foreach (KeyValuePair<Container, CityChests.Kept[]> chest in roled)
			{
				if (chest.Key == from || CityChests.Misplaced(chest.Value, facts))
				{
					continue;
				}
				int fits = CityChests.RoomIn(chest.Value, chest.Key, item);
				float distance = Vector3.Distance(chest.Key.transform.position, from.transform.position);
				if (fits > 0 && distance < bestDistance)
				{
					best = chest.Key;
					bestDistance = distance;
					room = fits;
				}
			}
			return(best);
		}

		/// <summary>
		/// Why a viking carries something from one of a city's chests to another
		/// </summary>
		internal enum ChestRun
		{
			Sort,
			ShopWood,
			Stock,
			Fetch,
			FarmDrops
		}

		/// <summary>
		/// Carrying something from one of a city's chests to another - walking to the first and taking as much of it as
		/// the other has room for and the viking can carry, then walking to the other and putting it in. What it carries
		/// is carried as loot, so when the job ends early it's still put away in a chest that keeps it
		/// </summary>
		private class SortChestsJob : Job
		{
			private readonly Container from;
			private readonly Container to;
			private readonly string prefab;
			private readonly int wanted;
			private readonly ChestRun run;
			private bool taken;
			private int moved;
			private float actAt = -1f;
			private float renewAt;

			/// <summary>
			/// Makes the job, with what it claimed already claimed - for sorting the chest it takes from, for a shop's wood
			/// the chest it stocks, and for a fetch or stocking run the city's order
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="source">The chest it takes from</param>
			/// <param name="target">The chest it puts in</param>
			/// <param name="item">The item's prefab</param>
			/// <param name="count">How many to carry</param>
			/// <param name="why">Why it carries it</param>
			public SortChestsJob(VillageLife owner, Container source, Container target, string item, int count, ChestRun why) : base(owner)
			{
				from = source;
				to = target;
				prefab = item;
				wanted = count;
				run = why;
			}

			/// <summary>
			/// Describes the job for the debug hover text
			/// </summary>
			/// <returns>Its name and what it carries</returns>
			public override string Describe()
			{
				return(RunName(run) + " (" + (taken ? moved + " " : wanted + " ") + prefab + ")");
			}

			/// <summary>
			/// Lists the city's order a fetch or stocking run is for
			/// </summary>
			/// <param name="orders">The orders, added to</param>
			public override void AddOrders(List<CityWorkOrders.Order> orders)
			{
				if (run == ChestRun.Fetch || run == ChestRun.Stock)
				{
					orders.Add(new CityWorkOrders.Order { Kind = ((run == ChestRun.Fetch) ? CityWorkOrders.Kind.Fetch : CityWorkOrders.Kind.Stock), Item = prefab });
				}
			}

			/// <summary>
			/// Takes the items from the first chest, then puts them in the other - for a fetch or stocking run renewing its
			/// claim on the city's order every OrderRenewInterval seconds, since a run can last longer than a claim (see
			/// CityOrderClaims.ClaimSeconds)
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once they're put in, or the chests can't be reached or used</returns>
			public override bool Tick(float dt)
			{
				if ((run == ChestRun.Fetch || run == ChestRun.Stock) && Time.time >= renewAt)
				{
					renewAt = Time.time + OrderRenewInterval;
					life.RenewOrder((run == ChestRun.Fetch) ? CityWorkOrders.Kind.Fetch : CityWorkOrders.Kind.Stock, prefab);
				}
				Container chest = (taken ? to : from);
				if (chest == null || !life.Usable(chest))
				{
					return(true);
				}
				if (!life.AtChest(chest))
				{
					life.GoToChest(dt, chest);
					if (life.moveFailed)
					{
						life.moveFailed = false;
						life.Avoid(chest.m_nview);
						return(true);
					}
					return(false);
				}
				if (actAt < 0f)
				{
					life.Face(chest.transform.position);
					VikingPoses.Interact(life.humanoid);
					life.ShowChestOpen(chest);
					actAt = Time.time + ReachTime;
					return(false);
				}
				if (Time.time < actAt)
				{
					return(false);
				}
				actAt = -1f;
				if (!taken)
				{
					moved = life.TakeAsLoot(from, prefab, wanted);
					taken = true;
					return(moved <= 0);
				}
				foreach (ItemDrop.ItemData loot in life.humanoid.GetInventory().m_inventory.FindAll((ItemDrop.ItemData carried) => IsCarriedFor(carried, CarryLoot) && carried.m_dropPrefab != null && carried.m_dropPrefab.name == prefab))
				{
					life.PutLoot(to, loot);
				}
				TestLog.Count(RunName(run), prefab, moved);
				if (run == ChestRun.Fetch || run == ChestRun.Stock)
				{
					CityOrderLog.Done(life.village, (run == ChestRun.Fetch) ? CityWorkOrders.Kind.Fetch : CityWorkOrders.Kind.Stock, prefab, moved);
				}
				return(true);
			}

			/// <summary>
			/// For a fetch or stocking run, gives back the city's order it claimed
			/// </summary>
			public override void End()
			{
				if (run == ChestRun.Fetch || run == ChestRun.Stock)
				{
					life.GiveBackOrder((run == ChestRun.Fetch) ? CityWorkOrders.Kind.Fetch : CityWorkOrders.Kind.Stock, prefab);
				}
			}
		}

		/// <summary>
		/// Names why a viking carries something between a city's chests, for the debug hover and the test log's totals
		/// </summary>
		/// <param name="run">Why</param>
		/// <returns>The name</returns>
		internal static string RunName(ChestRun run)
		{
			switch (run)
			{
				case ChestRun.ShopWood:
					return("Stocking a shop's wood");
				case ChestRun.Stock:
					return("Stocking a shop's ingredients");
				case ChestRun.Fetch:
					return("Fetching from the farm");
				case ChestRun.FarmDrops:
					return("Taking in the farm's pelts and trophies");
			}
			return("Sorting the chests");
		}

		/// <summary>
		/// Takes an item out of a chest the viking has reached, as many as it wants and can carry, to carry as loot
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <param name="name">The item's prefab name</param>
		/// <param name="wanted">How many it wants</param>
		/// <returns>How many it took</returns>
		private int TakeAsLoot(Container chest, string name, int wanted)
		{
			if (wanted <= 0 || !OpenChest(chest))
			{
				return(0);
			}
			Inventory store = chest.GetInventory();
			int taken = 0;
			foreach (ItemDrop.ItemData item in store.m_inventory.FindAll((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == name && !VikingItems.IsCarried(stored)))
			{
				if (taken >= wanted)
				{
					break;
				}
				int took = Carry(item, Mathf.Min(wanted - taken, item.m_stack), CarryLoot);
				if (took <= 0)
				{
					break;
				}
				store.RemoveItem(item, took);
				taken += took;
			}
			return(taken);
		}
	}
}
