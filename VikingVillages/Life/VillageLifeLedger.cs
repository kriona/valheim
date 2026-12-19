using System.Collections.Generic;
using Kriona.Vikings;

namespace VikingVillages
{
	internal partial class VillageLife
	{
		/// <summary>
		/// Counts a city's ledger (see CityLedger) - its chests by whether food is delivered to them, what its loaded
		/// vikings carry, what lies in it, what its quests out are bringing home, what it holds back, how much of each
		/// foraged plant its chests keep, how much lox meat it's short and its food level
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="previous">The ledger it had before, whose food level it keeps while none of its vikings are loaded, or null</param>
		/// <returns>The ledger</returns>
		internal static CityLedger CountLedger(Village village, CityLedger previous)
		{
			CityLedger ledger = new CityLedger { At = NetTime.Now() };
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
			foreach (Character character in village.Vikings())
			{
				foreach (ItemDrop.ItemData item in CarriedBy(character as Humanoid))
				{
					if (item.m_dropPrefab != null && !VikingItems.IsProp(item))
					{
						CityLedger.Add(ledger.Carried, PrefabNames.Of(item.m_dropPrefab), item.m_stack);
					}
				}
			}
			foreach (ItemDrop drop in ItemDrop.s_instances)
			{
				if (drop != null && drop.m_nview != null && drop.m_nview.IsValid() && drop.m_itemData.m_dropPrefab != null && village.OwnsPiece(drop.transform.position) && village.Contains(drop.transform.position))
				{
					CityLedger.Add(ledger.Lying, PrefabNames.Of(drop.m_itemData.m_dropPrefab), drop.m_itemData.m_stack);
				}
			}
			foreach (QuestRecord quest in VillageQuests.ReadAll(village))
			{
				foreach (KeyValuePair<string, int> item in QuestBringsHome(quest))
				{
					CityLedger.Add(ledger.OnTheWay, item.Key, item.Value);
				}
			}
			foreach (KeyValuePair<string, int> held in LookAtFields(village).Held)
			{
				CityLedger.Add(ledger.HeldBack, held.Key, held.Value);
			}
			CityLedger.Add(ledger.HeldBack, CityFood.LoxMeat, CityChests.BakeryLoxMeat);
			CityLedger.Add(ledger.HeldBack, CityFood.Cloudberry, CityChests.BakeryCloudberries);
			foreach (string plant in CityNeeds.Foraged)
			{
				ledger.Kept[plant] = CityNeeds.KeptLimit(chests, plant);
			}
			ledger.LoxMeatShort = CityFood.LoxMeatShort(chests);
			bool known = (previous != null && previous.FoodCounted);
			ledger.FoodCounted = CityFood.CountFood(village, chests, ledger.Carried, known, (known ? previous.Food : CityFood.Level.Enough), out ledger.Food, out ledger.FoodCount, out ledger.PCFoodLeft);
			if (!ledger.FoodCounted && known)
			{
				ledger.FoodCounted = true;
				ledger.Food = previous.Food;
				ledger.FoodCount = previous.FoodCount;
			}
			return(ledger);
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
		/// Forgets the inventories CarriedBy read as the world is left
		/// </summary>
		internal static void ForgetLedgerCarried()
		{
			savedCarried.Clear();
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
