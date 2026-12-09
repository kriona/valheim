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
		/// Finds a delivery for a city's Chef, Baker or Brewer in the last CityDeliveries.Window hours of their work -
		/// one of what they deliver for a chest it's delivered to whose building's chests of it hold less than 3 days of
		/// it for those who live there (see HeldInBuilding), from the chest it's kept in, carrying as much as it's short
		/// of, the chest has room for, the chest it's kept in holds and they can carry (see CityDeliveries)
		/// </summary>
		/// <returns>The job, or null when every place has its food and mead, or it isn't time to deliver</returns>
		private Job FindDeliveryWork()
		{
			if (village == null || !village.IsCity())
			{
				return(null);
			}
			ZDO zdo = nview.GetZDO();
			CityProfessions.Profession profession = CityProfessions.Of(zdo);
			string[] items = CityDeliveries.Delivers(profession);
			if (items.Length == 0 || CitySchedule.UntilPartEndNow(zdo) > CityDeliveries.Window)
			{
				return(null);
			}
			List<Container> chests = UsableChests();
			float dayLength = ((EnvMan.instance != null) ? EnvMan.instance.m_dayLengthSec : 1800f);
			foreach (Container to in chests)
			{
				string role = CityChests.RoleNameOf(to);
				if (!CityDeliveries.DeliversTo(profession, role) || Avoided(to.m_nview.GetZDO().m_uid) || ClaimedByOther(to.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				Residents(to.transform.position, out int pcs, out int npcs);
				foreach (string item in items)
				{
					int target = CityDeliveries.Target(item, pcs, npcs, dayLength, (CityFood.CityMeal(item) ? CityFood.BurnTime(item) : 0f));
					int shortBy = target - HeldInBuilding(chests, to, item);
					if (shortBy <= 0)
					{
						continue;
					}
					Container from = Nearest(chests.FindAll((Container chest) => CityChests.RoleNameOf(chest) == CityDeliveries.Sources[item] && CityChests.Held(chest, item) > 0));
					ItemDrop.ItemData sample = ((from != null) ? from.GetInventory().GetAllItems().Find((ItemDrop.ItemData stored) => stored.m_dropPrefab != null && stored.m_dropPrefab.name == item) : null);
					int room = ((sample != null) ? CityChests.RoomIn(CityChests.KeepsOf(to), to, sample) : 0);
					shortBy = Mathf.Min(shortBy, room);
					if (shortBy <= 0 || !ClaimWork(to.m_nview.GetZDO().m_uid))
					{
						continue;
					}
					return(new SortChestsJob(this, from, to, item, shortBy, ChestRun.Deliver));
				}
			}
			return(null);
		}

		/// <summary>
		/// Finds something for a city's Chef to fetch from the farm (see CityDeliveries.Fetches) - onions or lox meat for
		/// the Cookhouse's chest of it while it has room, from the Farmhouse's chests holding some, as much as it takes
		/// and they can carry
		/// </summary>
		/// <returns>The job, or null when the chests are full or the farm has none</returns>
		private Job FindFetchWork()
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
				if (room <= 0 || !ClaimWork(to.m_nview.GetZDO().m_uid))
				{
					continue;
				}
				return(new SortChestsJob(this, from, to, fetch.Item, room, ChestRun.Fetch));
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
	}
}
