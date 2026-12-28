using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// How far a city viking's jobs take it, by its profession (see CITIES.md's Schedules) - most stay inside the walls,
	/// some go out to the farms but no farther, and the Hunters, Foragers and Woodcutters, whose work lies out in the
	/// wilds, and the Maintenance Worker, who sees to the city's pieces wherever they stand, go wherever their jobs take
	/// them. It holds for jobs, never for a quest, a fight or running from one
	/// </summary>
	internal static class CityRange
	{
		/// <summary>
		/// Where a city viking's jobs may take it
		/// </summary>
		internal enum Range
		{
			City,
			CityAndFarm,
			Anywhere
		}

		/// <summary>
		/// How far past a farm's own ground and its path out from the gate still counts as the farm, in meters
		/// </summary>
		internal const float FarmReach = 4f;
		internal const float FarmPathReach = 1.5f;

		/// <summary>
		/// Works out where a profession's jobs may take a viking
		/// </summary>
		/// <param name="profession">The profession</param>
		/// <returns>Where</returns>
		internal static Range Of(CityProfessions.Profession profession)
		{
			switch (profession)
			{
				case CityProfessions.Profession.None:
				case CityProfessions.Profession.Hunter:
				case CityProfessions.Profession.Forager:
				case CityProfessions.Profession.Woodcutter:
				case CityProfessions.Profession.MaintenanceWorker:
					return(Range.Anywhere);
				case CityProfessions.Profession.Jarl:
				case CityProfessions.Profession.Baker:
				case CityProfessions.Profession.Brewer:
				case CityProfessions.Profession.Chef:
				case CityProfessions.Profession.Farmer:
				case CityProfessions.Profession.FarmGuard:
				case CityProfessions.Profession.Weaver:
					return(Range.CityAndFarm);
				default:
					return(AddedProfessions.All.Of(profession)?.Range ?? Range.City);
			}
		}

		/// <summary>
		/// Checks whether a range lets a viking's jobs take it to a point - within the walls, out to the moat's near bank
		/// so the towers jutting out past them count, or on a farm or its path out from the gate for one that goes out to
		/// the farms
		/// </summary>
		/// <param name="plan">The city's plan</param>
		/// <param name="range">The viking's range</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>True when it does</returns>
		internal static bool Allows(CityPlan plan, Range range, Vector2 point)
		{
			if (range == Range.Anywhere || plan.Walls.Line.Grow(plan.MoatFrom).Contains(point))
			{
				return(true);
			}
			if (range == Range.City)
			{
				return(false);
			}
			foreach (CityFarms.Farm farm in plan.Farms)
			{
				if (farm.Box.Grow(FarmReach).Contains(point) || farm.Path.Grow(FarmPathReach).Contains(point))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Finds which of a city's farms a point is out on - outside the walls and the moat's near bank, on the farm's
		/// own ground or its path out from the gate, or within a reach of either
		/// </summary>
		/// <param name="inside">The walls out to the moat's near bank, in the city's coordinates</param>
		/// <param name="farms">The city's farms</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <param name="reach">How far past a farm's ground and its path still counts, in meters</param>
		/// <returns>The farm's index in the list, or -1 when the point is inside the walls or on no farm</returns>
		internal static int FarmAt(CityLayout.Box inside, List<CityFarms.Farm> farms, Vector2 point, float reach)
		{
			if (inside.Contains(point))
			{
				return(-1);
			}
			for (int i = 0; i < farms.Count; i++)
			{
				if (farms[i].Box.Grow(reach).Contains(point) || farms[i].Path.Grow(reach).Contains(point))
				{
					return(i);
				}
			}
			return(-1);
		}

		/// <summary>
		/// Finds which of a city's farms a spot in the world is out on (see FarmAt(CityLayout.Box, List, Vector2, float))
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="point">The spot</param>
		/// <param name="reach">How far past a farm's ground and its path still counts, in meters</param>
		/// <returns>The farm's index, or -1 when the spot is on none, or the village isn't a city or its plan can't be
		/// made</returns>
		internal static int FarmAt(Village village, Vector3 point, float reach)
		{
			if (village == null || !village.IsCity())
			{
				return(-1);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(-1);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			return(FarmAt(plan.Walls.Line.Grow(plan.MoatFrom), plan.Farms, new Vector2(point.x - anchor.x, point.z - anchor.z), reach));
		}

		/// <summary>
		/// Checks whether a city viking's jobs may take it to a spot in the world - only inside the walls through a raid on
		/// its city, whatever its profession
		/// </summary>
		/// <param name="village">Its city</param>
		/// <param name="profession">Its profession</param>
		/// <param name="point">The spot</param>
		/// <returns>True when they may, or when the city's plan can't be made</returns>
		public static bool Allows(Village village, CityProfessions.Profession profession, Vector3 point)
		{
			return(Allows(village, Of(profession), point));
		}

		/// <summary>
		/// Checks whether a viking's jobs may take it to a spot, with the range it keeps to - inside the walls for every
		/// viking through a raid on its city
		/// </summary>
		/// <param name="village">Its city</param>
		/// <param name="range">The range it keeps to</param>
		/// <param name="point">The spot</param>
		/// <returns>True when they may, or when the city's plan can't be made</returns>
		public static bool Allows(Village village, Range range, Vector3 point)
		{
			if (village == null || !village.IsCity())
			{
				return(true);
			}
			// Through a raid, every viking's work keeps it inside the walls
			if (VillageRaids.On(village))
			{
				range = Range.City;
			}
			if (range == Range.Anywhere)
			{
				return(true);
			}
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null)
			{
				return(true);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			return(Allows(plan, range, new Vector2(point.x - anchor.x, point.z - anchor.z)));
		}
	}
}
