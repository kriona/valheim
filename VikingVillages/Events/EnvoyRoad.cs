using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// The road a city's Dvergr envoy walks in along - from the far end of the stone path out through the first gate's
	/// farm to the gate, where the Jarl waits for it - kept clear of the world's monster spawns from the morning it's
	/// expected until it has come to its spots (see EnvoyRoadSpawnPatch)
	/// </summary>
	/// <remarks>
	/// The day's events are rolled for and kept by the client that runs the city (see VillageEvents), while monsters are
	/// spawned by the client that owns their zone, so the city's client notes on its anchor whether the envoy is awaited
	/// </remarks>
	internal static class EnvoyRoad
	{
		/// <summary>
		/// On a city's anchor, that its envoy is awaited - expected today, or on its way in
		/// </summary>
		public static readonly int AwaitedKey = "kriona.VikingVillages.envoyAwaited".GetStableHashCode();

		/// <summary>
		/// How far from the road no monster spawns while the envoy is awaited, in meters
		/// </summary>
		internal const float SpawnClear = 60f;

		/// <summary>
		/// Finds a city's envoy road - the far end of the stone path out through the farm outside its first gate, on the
		/// farm's ground, and the gate, at the city's height
		/// </summary>
		/// <param name="village">The village</param>
		/// <param name="start">Where the road starts, where the envoy comes from</param>
		/// <param name="gate">The gate</param>
		/// <returns>False when the village isn't a city, or its plan has no farm outside a gate</returns>
		public static bool Find(Village village, out Vector3 start, out Vector3 gate)
		{
			start = Vector3.zero;
			gate = Vector3.zero;
			CityPlan plan = ((village != null && village.Zdo != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null || plan.Walls.Gates.Length == 0 || plan.Farms.Count == 0)
			{
				return(false);
			}
			// The farms are laid out one for each of the first gates, in the gates' order
			CityFarms.Farm farm = plan.Farms[0];
			Vector2 end = CityRoads.FarmPathEnd(farm);
			Vector3 anchor = village.Zdo.GetPosition();
			float level = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y);
			start = new Vector3(anchor.x + end.x, level + farm.LevelAt(end), anchor.z + end.y);
			gate = new Vector3(anchor.x + plan.Walls.Gates[0].x, level, anchor.z + plan.Walls.Gates[0].y);
			return(true);
		}

		/// <summary>
		/// Notes on a city's anchor whether its envoy is awaited - still to come today, or some of it there and not yet
		/// come to its spots - on the client that runs it
		/// </summary>
		/// <param name="city">The city, run by this client</param>
		public static void Note(Village city)
		{
			if (city.Zdo == null)
			{
				return;
			}
			bool awaited = (VillageEvents.Expected(city, EnvoyEvent.Event) || EnvoyLife.Arriving(city));
			if (city.Zdo.GetBool(AwaitedKey) != awaited)
			{
				city.Zdo.Set(AwaitedKey, awaited);
			}
		}

		/// <summary>
		/// Checks whether a monster spawning at a point would be within SpawnClear of the road of a loaded city whose envoy
		/// is awaited
		/// </summary>
		/// <param name="point">Where it would spawn</param>
		/// <returns>True when it would</returns>
		public static bool Blocks(Vector3 point)
		{
			foreach (Village village in Village.Loaded())
			{
				if (village.Zdo == null || !village.IsCity() || !village.Zdo.GetBool(AwaitedKey) || !Find(village, out Vector3 start, out Vector3 gate))
				{
					continue;
				}
				if (Near(new Vector2(point.x, point.z), new Vector2(start.x, start.z), new Vector2(gate.x, gate.z), SpawnClear))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Checks whether a point is within a reach of a road, seen from above
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="start">One end of the road</param>
		/// <param name="end">The other end</param>
		/// <param name="reach">How near counts, in meters</param>
		/// <returns>True when it is</returns>
		internal static bool Near(Vector2 point, Vector2 start, Vector2 end, float reach)
		{
			return(Vector2.Distance(point, CityRoads.Closest(point, start, end)) <= reach);
		}
	}
}
