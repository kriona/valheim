using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The farm a city's Farmer or Farm Guard works first - harvesting, planting and taking what it plants with from its
	/// own farm, and going over to the other farm only once its own has nothing left for it
	/// </summary>
	internal partial class VillageLife
	{
		/// <summary>
		/// How far past a farm's ground a spot still counts as on it, in meters - enough for its Farmhouse's chests
		/// </summary>
		private const float HomeFarmReach = 10f;

		/// <summary>
		/// Finds the farm a city's Farmer or Farm Guard works first - by its place among the city's vikings of its
		/// profession, taking turns over the farms the way the Farmers do at the gates in the morning (see
		/// CityGateWait.FarmerGate) - two Farmers and a Farm Guard to each - so a Farmer's is the one outside the gate it
		/// waits at
		/// </summary>
		/// <returns>The farm's index, or -1 for any other viking, outside a city, or when the city's plan can't be
		/// made</returns>
		private int HomeFarm()
		{
			if (village == null || !village.IsCity())
			{
				return(-1);
			}
			CityProfessions.Profession profession = CityProfessions.Of(nview.GetZDO());
			if (profession != CityProfessions.Profession.Farmer && profession != CityProfessions.Profession.FarmGuard)
			{
				return(-1);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(-1);
			}
			return(CityGateWait.FarmerGate(ProfessionRank(profession), Mathf.Min(plan.Farms.Count, plan.Walls.Gates.Length)));
		}

		/// <summary>
		/// Finds which of the city's farms a spot is on, its Farmhouse included (see CityRange.FarmAt)
		/// </summary>
		/// <param name="point">The spot</param>
		/// <returns>The farm's index, or -1 when it's on none</returns>
		private int FarmOf(Vector3 point)
		{
			return(CityRange.FarmAt(village, point, HomeFarmReach));
		}

		/// <summary>
		/// Checks whether a spot is on a farm - any spot when there's no farm to keep to
		/// </summary>
		/// <param name="point">The spot</param>
		/// <param name="farm">The farm's index, or -1 for any spot</param>
		/// <returns>True when it is</returns>
		private bool OnFarm(Vector3 point, int farm)
		{
			return(farm < 0 || FarmOf(point) == farm);
		}

		/// <summary>
		/// Finds the nearest chest on a farm holding an item, or else the nearest of the village's chests holding it (see
		/// ChestWithCraft) - so a viking working a farm takes what it plants and works with from that farm's Farmhouse
		/// before going anywhere else
		/// </summary>
		/// <param name="name">The item's prefab name</param>
		/// <param name="farm">The farm's index, or -1 for the nearest chest anywhere</param>
		/// <returns>The chest, or null when none holds any</returns>
		private Container FarmChestWithCraft(string name, int farm)
		{
			if (farm >= 0)
			{
				Container local = ChestWithCraft(name, UsableChests().FindAll((Container chest) => FarmOf(chest.transform.position) == farm));
				if (local != null)
				{
					return(local);
				}
			}
			return(ChestWithCraft(name));
		}
	}
}
