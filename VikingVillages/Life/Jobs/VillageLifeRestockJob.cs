using Kriona.Vikings;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city viking living in the barracks restocking its own food and healing meads from the barracks' chest of
	/// delivered food on waking (see CityRestock)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds the chest of delivered food in the viking's own home it restocks from - in a city, the barracks' chest
		/// (see CityRestock.ChestRole), while it holds something the viking is short of
		/// </summary>
		/// <returns>The chest, or null when the viking doesn't live in the barracks or is short of nothing the chest
		/// holds</returns>
		private Container FindRestockChest()
		{
			if (village == null || !village.IsCity() || !Home(out VillagePaths.House home))
			{
				return(null);
			}
			Container chest = UsableChests().Find((Container found) => CityChests.RoleNameOf(found) == CityRestock.ChestRole && Village.InHouse(home, found.transform.position, DeliveryHousePadding));
			if (chest == null || Avoided(chest.m_nview.GetZDO().m_uid))
			{
				return(null);
			}
			bool npc = Peaceful();
			foreach (ItemDrop.ItemData item in chest.GetInventory().GetAllItems())
			{
				if (RestockWanted(item, npc, chest) > 0)
				{
					return(chest);
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out how many of a chest's item the viking takes for itself - short of what it keeps (see
		/// CityRestock.Kept), leaving a food an NPC viking leaves to the PC vikings (see CityLeavesFood)
		/// </summary>
		/// <param name="item">The chest's item</param>
		/// <param name="npc">Whether the viking is an NPC viking</param>
		/// <param name="chest">The chest</param>
		/// <returns>How many it takes</returns>
		private int RestockWanted(ItemDrop.ItemData item, bool npc, Container chest)
		{
			if (item.m_dropPrefab == null || (VikingFood.IsFood(item) && CityLeavesFood(item)))
			{
				return(0);
			}
			string prefab = item.m_dropPrefab.name;
			return(CityRestock.Wanted(prefab, npc, OwnCount(prefab), chest.GetInventory().CountItems(item.m_shared.m_name)));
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
			bool npc = Peaceful();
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
					if (VikingFood.IsFood(taken))
					{
						FoodLedger.Out(village, "restocked from the barracks", taken, wanted);
					}
					TestLog.Count("Restocked from the barracks", TestLog.ItemName(taken), wanted);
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
		/// chest - the food it restocked from the barracks
		/// </summary>
		/// <returns>True when it ate</returns>
		private bool EatOwnInCity()
		{
			return(village != null && village.IsCity() && Time.time >= eatAgainAt && EatCarried("Eaten from own food in a city", true));
		}

		/// <summary>
		/// A viking walking to the barracks' chest of delivered food and taking its own food and healing meads from it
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
