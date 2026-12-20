using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's Smith crafting arrows for the barracks, and its Weaver and Tavernkeepers crafting what the city keeps
	/// (see ArrowJob, CityArrows and CityCrafts)
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// Seconds between a Weaver's or Tavernkeeper's looks for something to craft, and when the viking next looks, in
		/// Time.time seconds
		/// </summary>
		private const float CityCraftInterval = 15f;
		private float nextCityCraft;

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
				if (IsCarriedFor(item, CarryLoot) && item.m_dropPrefab != null && PrefabNames.Of(item.m_dropPrefab) == prefab)
				{
					carried += item.m_stack;
				}
			}
			return(room != int.MaxValue && room - carried >= batch);
		}

		/// <summary>
		/// Carries what a city's Smith, Weaver or Tavernkeeper crafted, as loot for the chest that keeps it - dropping
		/// what it has no room to carry at its feet, where it's picked up like any loot
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <param name="amount">How many it made</param>
		private void CarryCityCraft(string prefab, int amount)
		{
			ItemDrop.ItemData made = ItemOf(prefab);
			if (made == null)
			{
				return;
			}
			int carried = Carry(made, amount, CarryLoot);
			if (carried < amount)
			{
				ItemDrop.DropItem(made, amount - carried, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
			}
		}

		/// <summary>
		/// Finds something for a city's Weaver or Tavernkeeper to craft (see CityCrafts) - the first of their profession's
		/// items the city holds fewer of than it keeps, counting what the viking carries, that the city's stations and
		/// chests can make. The Midsummer Crown, whose recipe the game has turned off, is crafted from dandelions at a
		/// workbench, and the Horn of Celebration from its recipe even though it's turned off
		/// </summary>
		/// <returns>The job, or null when nothing's wanted or nothing wanted can be made</returns>
		private Job FindCityCraftWork()
		{
			if (village == null || !village.IsCity() || Time.time < nextCityCraft)
			{
				return(null);
			}
			nextCityCraft = Time.time + CityCraftInterval;
			foreach (string item in CityCrafts.Makes(CityProfessions.Of(nview.GetZDO())))
			{
				if (!CityCraftWanted(item))
				{
					continue;
				}
				ArrowPlan plan = PlanCityCraft(item, out string missing);
				if (plan == null || plan.Station == null)
				{
					if (missing != null)
					{
						TestLog.Count("City crafts not made, by what they lacked", item + " (no " + missing + ")");
					}
					continue;
				}
				string wanted = item;
				plan.ForCity = true;
				plan.CityWanted = () => CityCraftWanted(wanted);
				bool woodLeft = (plan.Wood <= 0 || Time.time >= noWoodUntil || CarriedWood() >= plan.Wood || FindWoodChest() != null);
				if (woodLeft && ClaimObject(plan.Station.GetComponent<ZNetView>()))
				{
					return(new ArrowJob(this, plan));
				}
			}
			return(null);
		}

		/// <summary>
		/// Works out how a city's Weaver or Tavernkeeper crafts an item - from the game's recipe, even one it has turned
		/// off, or for the Midsummer Crown, from dandelions at a workbench
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <param name="missing">Set to the first ingredient the city is short of, or null</param>
		/// <returns>The plan, or null when it can't be made</returns>
		private ArrowPlan PlanCityCraft(string item, out string missing)
		{
			if (item != CityCrafts.Crown)
			{
				return(PlanCraft(item, out missing, true));
			}
			missing = null;
			CraftingStation bench = FindStation(CityCrafts.CrownStation.GetStableHashCode());
			if (bench == null)
			{
				return(null);
			}
			if (CraftStock(CityCrafts.CrownIngredient, UsableChests()) < CityCrafts.CrownIngredientAmount)
			{
				missing = CityCrafts.CrownIngredient;
				return(null);
			}
			ArrowPlan plan = new ArrowPlan { Prefab = item, Batch = 1, Station = bench };
			plan.Others.Add(new KeyValuePair<string, int>(CityCrafts.CrownIngredient, CityCrafts.CrownIngredientAmount));
			return(plan);
		}

		/// <summary>
		/// Checks whether the city wants another of an item a Weaver or Tavernkeeper crafts - its chests of it (see
		/// CityCrafts.Chests), what the viking carries of it and what the vikings of the taverns and barracks hold of it
		/// for a celebration (see CityFestiveGear.Lent) hold fewer than it keeps - and those chests have room for another
		/// past what the viking carries, so it never crafts one no chest takes
		/// </summary>
		/// <param name="item">The item's prefab name</param>
		/// <returns>True when it does</returns>
		private bool CityCraftWanted(string item)
		{
			string[] roles = CityCrafts.Chests(item);
			ItemDrop.ItemData sample = RoomSample(item);
			int held = 0;
			int room = 0;
			foreach (Container chest in UsableChests())
			{
				if (System.Array.IndexOf(roles, CityChests.RoleNameOf(chest)) >= 0)
				{
					held += CityChests.Held(chest, item);
					if (sample != null)
					{
						room += CityChests.RoomIn(CityChests.KeepsOf(chest), chest, sample);
					}
				}
			}
			int carriedCount = 0;
			foreach (ItemDrop.ItemData carried in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(carried, CarryLoot) && carried.m_dropPrefab != null && PrefabNames.Of(carried.m_dropPrefab) == item)
				{
					carriedCount += carried.m_stack;
				}
			}
			held += carriedCount + CityFestiveGear.Lent(village, item);
			return(held < CityCrafts.Target(item) && room - carriedCount >= 1);
		}
	}
}
