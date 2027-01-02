using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city viking restocking its own food for the day and its meads from its home's food chests on waking (see
	/// CityRestock)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds a food chest in the viking's own home it restocks from - in a city, the nearest one food and mead are
		/// delivered to or from (see CityRestock.RestocksFrom) that holds something the viking is short of. A harbor's mage
		/// restocks from the Cookhouse's chest of its eitr food too, wherever it lives (see CityMageFood)
		/// </summary>
		/// <returns>The chest, or null when the viking isn't a city's or is short of nothing those chests hold</returns>
		private Container FindRestockChest()
		{
			if (village == null || !village.IsCity() || !Home(out VillagePaths.House home))
			{
				return(null);
			}
			bool npc = NPCDiet();
			bool eitrFed = (EatsAsMage() && CityMageFood.FoodsOf(CityKind.BaseOf(village)).Length > 0);
			Container nearest = null;
			float nearestDistance = float.MaxValue;
			foreach (Container chest in UsableChests())
			{
				string role = CityChests.RoleNameOf(chest);
				bool mages = (eitrFed && role == CityMageFood.Chest && CityReaches(chest.transform.position));
				bool own = (CityRestock.RestocksFrom(role) && Village.InHouse(home, chest.transform.position, DeliveryHousePadding));
				if (!(mages || own) || Avoided(chest.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				float distance = Vector3.Distance(chest.transform.position, transform.position);
				if (distance < nearestDistance && chest.GetInventory().GetAllItems().Exists((ItemDrop.ItemData item) => RestockWanted(item, npc, chest) > 0))
				{
					nearest = chest;
					nearestDistance = distance;
				}
			}
			return(nearest);
		}

		/// <summary>
		/// Works out how many of a chest's item the viking takes for itself - short of what it keeps (see
		/// CityRestock.Kept), leaving a food an NPC viking leaves to the PC vikings (see CityLeavesFood) and a harbor's
		/// stockpile (see PastStockpile). A PC or NPC Dvergr, who eats only to heal, takes no food
		/// </summary>
		/// <param name="item">The chest's item</param>
		/// <param name="npc">Whether the viking eats the NPC vikings' diet (see NPCDiet)</param>
		/// <param name="chest">The chest</param>
		/// <returns>How many it takes</returns>
		private int RestockWanted(ItemDrop.ItemData item, bool npc, Container chest)
		{
			if (item.m_dropPrefab == null || (VikingFood.IsFood(item) && (IsDvergr() || CityLeavesFood(item))))
			{
				return(0);
			}
			string prefab = item.m_dropPrefab.name;
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			return(CityRestock.Wanted(prefab, npc, dayLength, item.m_shared.m_foodBurnTime, OwnCount(prefab), PastStockpile(chest, item), CityFood.DietOf(village), EatsAsMage()));
		}

		/// <summary>
		/// Counts the items of a prefab the viking has of its own, leaving out what it carries for the village
		/// </summary>
		/// <param name="prefab">The prefab name</param>
		/// <returns>How many</returns>
		private int OwnCount(string prefab)
		{
			int count = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (item.m_dropPrefab != null && item.m_dropPrefab.name == prefab && !VikingItems.IsCarried(item))
				{
					count += item.m_stack;
				}
			}
			return(count);
		}

		/// <summary>
		/// Takes what the viking is short of from a chest it has reached, as its own (see RestockWanted)
		/// </summary>
		/// <param name="chest">The chest</param>
		/// <returns>False when it took nothing, or the chest couldn't be used</returns>
		private bool TakeRestock(Container chest)
		{
			if (!OpenChest(chest))
			{
				return(false);
			}
			Inventory own = humanoid.GetInventory();
			Inventory store = chest.GetInventory();
			bool npc = NPCDiet();
			bool changed = false;
			foreach (ItemDrop.ItemData item in store.GetAllItems().ToArray())
			{
				int wanted = Mathf.Min(RestockWanted(item, npc, chest), item.m_stack);
				if (wanted <= 0)
				{
					continue;
				}
				ItemDrop.ItemData taken = item.Clone();
				taken.m_stack = wanted;
				taken.m_equipped = false;
				if (own.CanAddItem(taken) && own.AddItem(taken))
				{
					store.RemoveItem(item, wanted);
					changed = true;
					TestLog.Count("Restocked from home", TestLog.ItemName(taken), wanted);
				}
			}
			if (changed)
			{
				own.Changed();
			}
			return(changed);
		}

		/// <summary>
		/// Has a city viking eat the food it has of its own when it eats now (see EatCarried), rather than going to a
		/// chest - the day's food it restocked from home, which the city's food ledger counts as the city's until it's
		/// eaten (see FoodLedger)
		/// </summary>
		/// <returns>True when it ate</returns>
		private bool EatOwnInCity()
		{
			return(village != null && village.IsCity() && Time.time >= eatAgainAt && EatCarried("Eaten from own food in a city", true, "eaten from own food"));
		}

		/// <summary>
		/// A viking walking to one of its home's food chests and taking its own food and meads from it
		/// </summary>
		private class RestockJob : Job
		{
			private readonly Container chest;
			private float actAt = -1f;

			/// <summary>
			/// Makes the job
			/// </summary>
			/// <param name="owner">The viking's life</param>
			/// <param name="store">The chest</param>
			public RestockJob(VillageLife owner, Container store) : base(owner)
			{
				chest = store;
			}

			/// <summary>
			/// Walks to the chest and takes what it's short of - leaving a chest it can't get to, or that has nothing for
			/// it after all, alone for a while
			/// </summary>
			/// <param name="dt">Seconds since the AI's last update</param>
			/// <returns>True once it's done, or it can't get to the chest</returns>
			public override bool Tick(float dt)
			{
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
				if (!life.TakeRestock(chest))
				{
					life.Avoid(chest.m_nview);
				}
				return(true);
			}
		}
	}
}
