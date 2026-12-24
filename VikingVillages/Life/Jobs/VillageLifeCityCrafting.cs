using System.Collections.Generic;
using Kriona.Vikings;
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
		/// On a city's Smith, Weaver or Tavernkeeper, until when in ZNet time ticks it's crafting for the city, renewed as
		/// it goes, and the hash of the prefab it's crafting, so the city doesn't craft more of it than it keeps
		/// </summary>
		private static readonly int CityCraftKey = "kriona.VikingVillages.vikingCityCraft".GetStableHashCode();
		private static readonly int CityCraftPrefabKey = "kriona.VikingVillages.vikingCityCraftPrefab".GetStableHashCode();

		/// <summary>
		/// Notes on the viking what it's crafting for its city for the next ClaimTime seconds, or that it's done
		/// </summary>
		/// <param name="prefab">The item's prefab name, or null once it's done</param>
		private void NoteCityCraft(string prefab)
		{
			if (nview != null && nview.IsValid() && nview.IsOwner())
			{
				nview.GetZDO().Set(CityCraftPrefabKey, ((prefab != null) ? prefab.GetStableHashCode() : 0));
			}
			SetDoing(CityCraftKey, prefab != null);
		}

		/// <summary>
		/// Counts the city's other vikings crafting an item for it now, on any client (see NoteCityCraft)
		/// </summary>
		/// <param name="prefab">The item's prefab name</param>
		/// <returns>How many are</returns>
		private int OthersCraftingForCity(string prefab)
		{
			int hash = prefab.GetStableHashCode();
			long now = NetTime.Now();
			int crafting = 0;
			foreach (Character other in village.Vikings())
			{
				ZDO zdo = ((other != humanoid && other.m_nview != null && other.m_nview.IsValid()) ? other.m_nview.GetZDO() : null);
				if (zdo != null && zdo.GetLong(CityCraftKey) > now && zdo.GetInt(CityCraftPrefabKey) == hash)
				{
					crafting++;
				}
			}
			return(crafting);
		}

		/// <summary>
		/// Finds arrows for a city's Smith to craft for the barracks - the best the city can make (see PlanCityArrows),
		/// while the barracks' chest for them has room for a batch past what's already on its way (see CityArrowsWanted).
		/// With the chest full, or the city short of what they take, there's nothing to craft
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
			return(woodLeft ? new ArrowJob(this, plan) : null);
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
		/// Checks whether the viking crafts another batch of some arrows for the barracks - in its work time, while the
		/// arrows it carries aren't due there (see CityArrowsDue), and while the barracks' chest for them has room for the
		/// batch past the arrows the city's vikings already carry for it and the batches others are crafting (see
		/// OthersCraftingForCity)
		/// </summary>
		/// <param name="prefab">The arrows' prefab name</param>
		/// <param name="batch">How many a craft makes</param>
		/// <returns>True when it does</returns>
		private bool CityArrowsWanted(string prefab, int batch)
		{
			string role = CityArrows.ChestFor(prefab);
			if (role == null || !CityLets(CityChores.Chore.Arrows) || CityArrowsDue(true))
			{
				return(false);
			}
			int waiting = OthersCraftingForCity(prefab) * batch;
			foreach (ItemDrop.ItemData item in humanoid.GetInventory().GetAllItems())
			{
				if (IsCityArrows(item) && CityArrows.ChestFor(PrefabNames.Of(item.m_dropPrefab)) == role)
				{
					waiting += item.m_stack;
				}
			}
			foreach (CarriedStock stock in LookAtCarriers(village).Carriers)
			{
				if (stock.Life != this)
				{
					waiting += CityArrows.Waiting(role, stock.Loot);
				}
			}
			return(CityArrows.WantsBatch(RoleRoom(role, prefab, UsableChests()), waiting, batch));
		}

		/// <summary>
		/// Seconds between looks at whether the arrows the viking carries are due at the barracks, and when it next looks,
		/// in Time.time seconds
		/// </summary>
		private const float ArrowTripInterval = 2f;
		private float nextArrowTripLook;

		/// <summary>
		/// Whether the arrows the viking carries are due at the barracks, which holds until it carries none, so a trip cut
		/// short is taken up again
		/// </summary>
		private bool arrowTripDue;

		/// <summary>
		/// Checks whether an item is arrows the viking carries as loot for a city's barracks (see CityArrows.ChestFor)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it is</returns>
		private bool IsCityArrows(ItemDrop.ItemData item)
		{
			return(IsCarriedFor(item, CarryLoot) && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo && item.m_dropPrefab != null && village != null && village.IsCity() && CityArrows.ChestFor(PrefabNames.Of(item.m_dropPrefab)) != null);
		}

		/// <summary>
		/// Checks whether the viking holds on to arrows it carries for the barracks rather than putting them away with the
		/// rest of its loot - a city's Smith in their work time, until they're due there (see CityArrowsDue)
		/// </summary>
		/// <param name="item">The item</param>
		/// <returns>True when it does</returns>
		private bool HoldsCityArrows(ItemDrop.ItemData item)
		{
			return(IsCityArrows(item) && CityLets(CityChores.Chore.Arrows) && !CityArrowsDue(true));
		}

		/// <summary>
		/// Checks whether the arrows the viking carries are due at the barracks (see CityArrows.TripFor), looked at every
		/// ArrowTripInterval seconds in its work time
		/// </summary>
		/// <param name="craftingLeft">False once it found nothing left to craft</param>
		/// <returns>True when they are, false while it holds on to them or carries none</returns>
		private bool CityArrowsDue(bool craftingLeft)
		{
			ItemDrop.ItemData arrows = humanoid.GetInventory().GetAllItems().Find(IsCityArrows);
			if (arrows == null)
			{
				arrowTripDue = false;
				return(false);
			}
			bool working = CityLets(CityChores.Chore.Arrows);
			if (arrowTripDue || (working && craftingLeft && Time.time < nextArrowTripLook))
			{
				return(arrowTripDue);
			}
			nextArrowTripLook = Time.time + ArrowTripInterval;
			string role = CityArrows.ChestFor(PrefabNames.Of(arrows.m_dropPrefab));
			Container store = UsableChests().Find((Container chest) => CityChests.RoleNameOf(chest) == role);
			int held = -1;
			if (store != null)
			{
				held = 0;
				foreach (ItemDrop.ItemData stored in store.GetInventory().GetAllItems())
				{
					held += stored.m_stack;
				}
			}
			CityArrows.Trip trip = CityArrows.TripFor(arrows.m_stack, VillageRaids.On(village), held, working, CarryRoom(arrows, CarryLoot), ArrowBatchDefault, craftingLeft);
			arrowTripDue = (trip != CityArrows.Trip.None);
			if (arrowTripDue)
			{
				TestLog.Count("Arrow trips to the barracks, by why", trip.ToString());
			}
			return(arrowTripDue);
		}

		/// <summary>
		/// Finds the trip taking the arrows the viking carries to the barracks, along with any other loot it carries, once
		/// they're due there (see CityArrowsDue)
		/// </summary>
		/// <param name="craftingLeft">False once it found nothing left to craft</param>
		/// <returns>The job, or null when it carries none, they aren't due, or it's holding on to its loot for now</returns>
		private Job FindArrowTrip(bool craftingLeft)
		{
			if (!CityArrowsDue(craftingLeft) || !MayPutLootAway())
			{
				return(null);
			}
			return(new LootJob(this, null, false, false, false));
		}

		/// <summary>
		/// Carries what a city's Smith, Weaver or Tavernkeeper crafted, as loot for the chest that keeps it - dropping
		/// what it has no room to carry at its feet, where it's picked up like any loot. A linen cape is made in the city's
		/// colors, either one at random in a city of two (see CityColors.CapeStyle)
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
			if (prefab == CityCrafts.LinenCape)
			{
				made.m_variant = CityColors.CapeStyle(CityColors.Of(village.Zdo), Random.Range(0, 1000));
			}
			int carried = Carry(made, amount, CarryLoot);
			if (carried < amount)
			{
				ItemDrop.DropItem(made, amount - carried, transform.position + transform.forward * 0.6f + Vector3.up * 0.5f, Quaternion.identity);
			}
		}

		/// <summary>
		/// Finds something for a city's Weaver or Tavernkeeper to craft (see CityCrafts) - the first of their profession's
		/// items the city holds fewer of than it keeps (see CityCraftWanted), that the city's stations and chests can make.
		/// The Midsummer Crown, whose recipe the game has turned off, is crafted from dandelions at a workbench, and the
		/// Horn of Celebration from its recipe even though it's turned off. A linen cape takes only what the city's goal
		/// leaves (see HasSpare), so its linen thread goes to better gear first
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
				if (item == CityCrafts.LinenCape && plan.Others.Exists((KeyValuePair<string, int> other) => !HasSpare(other.Key, other.Value, UsableChests(), item, 1)))
				{
					TestLog.Count("City crafts not made, by what they lacked", item + " (left for the goal)");
					continue;
				}
				string wanted = item;
				plan.ForCity = true;
				plan.CityWanted = () => CityCraftWanted(wanted);
				bool woodLeft = (plan.Wood <= 0 || Time.time >= noWoodUntil || CarriedWood() >= plan.Wood || FindWoodChest() != null);
				if (woodLeft)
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
		/// CityCrafts.Chests), what the viking carries of it, those others are crafting (see OthersCraftingForCity) and what
		/// the vikings of the taverns and barracks hold of it for a celebration (see CityFestiveGear.Lent) come to fewer
		/// than it keeps - and those chests have room for another past what the viking carries and the others craft, so it
		/// never crafts one no chest takes. A Jarl with no crown has the city want one more (see CityCrafts.CrownsWanted)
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
			int coming = OthersCraftingForCity(item);
			foreach (ItemDrop.ItemData carried in humanoid.GetInventory().GetAllItems())
			{
				if (IsCarriedFor(carried, CarryLoot) && carried.m_dropPrefab != null && PrefabNames.Of(carried.m_dropPrefab) == item)
				{
					coming += carried.m_stack;
				}
			}
			held += coming + CityFestiveGear.Lent(village, item);
			int target = ((item == CityCrafts.Crown) ? CityCrafts.CrownsWanted(CityJarlLacksCrown()) : CityCrafts.Target(item));
			return(held < target && room - coming >= 1);
		}
	}
}
