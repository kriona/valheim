using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Smith crafting arrows for the barracks (see ArrowJob and CityArrows)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Finds arrows for a city's Smith to craft for the barracks - the best the city can make (see PlanCityArrows),
		/// while the barracks' chest for them has room for a batch past what the Smith already carries. With the chest
		/// full, or the city short of what they take, there's nothing to craft
		/// </summary>
		/// <returns>The job, or null when there's nothing to craft</returns>
		private Job FindCityArrowWork()
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			ArrowPlan plan = PlanCityArrows();
			if (plan == null || !CityArrowsWanted(plan.Prefab, plan.Batch))
			{
				return(null);
			}
			bool woodLeft = (Time.time >= noWoodUntil || CarriedWood() >= plan.Wood || FindWoodChest() != null);
			if (!woodLeft || !ClaimObject(plan.Station.GetComponent<ZNetView>()))
			{
				return(null);
			}
			return(new ArrowJob(this, plan));
		}

		/// <summary>
		/// Works out the best arrows a city can craft among those its barracks keeps (see CityArrows.Chests)
		/// </summary>
		/// <returns>The arrows, or null when it can make none</returns>
		private ArrowPlan PlanCityArrows()
		{
			ItemDrop.ItemData sample = ItemOf(CityArrows.AmmoSample);
			if (sample == null)
			{
				return(null);
			}
			ArrowPlan plan = PlanArrows(sample.m_shared.m_ammoType, (string prefab) => CityArrows.ChestFor(prefab) != null);
			if (plan != null)
			{
				plan.ForCity = true;
			}
			return(plan);
		}

		/// <summary>
		/// Checks whether the barracks' chest for some arrows has room for another batch, past what the viking already
		/// carries of them
		/// </summary>
		/// <param name="prefab">The arrows' prefab name</param>
		/// <param name="batch">How many a craft makes</param>
		/// <returns>True when it does</returns>
		private bool CityArrowsWanted(string prefab, int batch)
		{
			string role = CityArrows.ChestFor(prefab);
			if (role == null)
			{
				return(false);
			}
			int room = RoleRoom(role, prefab, UsableChests());
			int carried = 0;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && item.m_dropPrefab.name == prefab)
				{
					carried += item.m_stack;
				}
			}
			return(room != int.MaxValue && room - carried >= batch);
		}

		/// <summary>
		/// Carries arrows a city's Smith crafted, as loot for the barracks' chest of them - dropping what it has no room
		/// to carry at its feet, where it's picked up like any loot
		/// </summary>
		/// <param name="prefab">The arrows' prefab name</param>
		/// <param name="amount">How many it made</param>
		private void CarryCityArrows(string prefab, int amount)
		{
			GameObject item = ObjectDB.instance.GetItemPrefab(prefab);
			ItemDrop drop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (drop == null)
			{
				return;
			}
			ItemDrop.ItemData arrows = drop.m_itemData.Clone();
			arrows.m_dropPrefab = item;
			int carried = Carry(arrows, amount, CarryLoot);
			if (carried < amount)
			{
				ItemDrop.DropItem(arrows, amount - carried, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
			}
		}
	}
}
