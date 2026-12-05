using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds which loaded city's walls a point is inside, for keeping monsters from spawning there and for telling who's
	/// in from who's out
	/// </summary>
	internal static class CityBounds
	{
		/// <summary>
		/// Finds the loaded city whose walls a point is inside
		/// </summary>
		/// <param name="point">The point</param>
		/// <returns>The city, or null when it's inside none</returns>
		public static Village CityAround(Vector3 point)
		{
			foreach (Village village in Village.Loaded())
			{
				if (village.IsCity() && Inside(village, point))
				{
					return(village);
				}
			}
			return(null);
		}

		/// <summary>
		/// Checks whether a point is inside a city's walls
		/// </summary>
		/// <param name="city">The city</param>
		/// <param name="point">The point</param>
		/// <returns>True when it is, false too when the city's plan can't be made</returns>
		public static bool Inside(Village city, Vector3 point)
		{
			CityPlan plan = CityBuilder.PlanOf(city.Zdo);
			if (plan == null)
			{
				return(false);
			}
			Vector3 anchor = city.Zdo.GetPosition();
			return(plan.Walls.Line.Contains(new Vector2(point.x - anchor.x, point.z - anchor.z)));
		}
	}
}
