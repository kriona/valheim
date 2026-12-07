using System.Collections.Generic;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// A city's dock out to its moored boat and the stone path down to it - the dock planned the way a village's is (see
	/// VillageDocks) the first time the city's boat is looked for, and built with the boat, with a stone path from the
	/// moat's outer side at the gate nearest where the dock meets the land, down to the dock (see CITIES.md's Layout)
	/// </summary>
	/// <remarks>
	/// The city is built whole before its boat is looked for, so the dock is planned over the ground as the city left it.
	/// The path is found once the ground between the gate and the dock has loaded, steering around what stands there and
	/// clearing the clutter off it the way a village's paths do, and left out when the only way runs through water
	/// </remarks>
	internal static class CityDock
	{
		/// <summary>
		/// How far past the moat's outer side the path is found from, so it starts on open ground, in meters - it's paved
		/// on back to the moat's side, where the drawbridge comes down
		/// </summary>
		internal const float GateClear = 2f;

		/// <summary>
		/// Half the stone path's width, in meters
		/// </summary>
		internal const float PathHalf = 1.5f;

		/// <summary>
		/// How far around the path's ends the ground is read for it to steer around what stands there, in meters
		/// </summary>
		private const float Margin = 20f;

		/// <summary>
		/// How far apart the ground between the gate and the dock is checked to have loaded, in meters
		/// </summary>
		private const float LoadStep = 16f;

		/// <summary>
		/// Gets how near where a village stands a quest's road has to reach the sea for the quest to sail from it -
		/// BoatRules.QuestSeaReach, measured from a city's moat rather than its middle (see Edge)
		/// </summary>
		/// <param name="village">The village</param>
		/// <returns>The reach, in meters</returns>
		internal static float SeaReach(Village village)
		{
			CityPlan plan = (village.IsCity() ? CityBuilder.PlanOf(village.Zdo) : null);
			return(BoatRules.QuestSeaReach + ((plan != null) ? Edge(plan.Walls.Line, plan.MoatTo) : 0f));
		}

		/// <summary>
		/// Works out how far a city's moat reaches from its middle, straight out to its farthest side
		/// </summary>
		/// <param name="line">The walls' line, in the city's coordinates</param>
		/// <param name="moatTo">How far past the walls' line the moat's outer side lies, in meters</param>
		/// <returns>The reach, in meters</returns>
		internal static float Edge(CityLayout.Box line, float moatTo)
		{
			return(Mathf.Max(Mathf.Max(-line.Min.x, line.Max.x), Mathf.Max(-line.Min.y, line.Max.y)) + moatTo);
		}

		/// <summary>
		/// Plans a city's dock out to where its boat goes - the spot nearest the city that a dock reaches - noting it on
		/// the city's anchor, where its boat is moored and its dock built from (see VillageShoreBoat.TryPlace)
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <returns>False when the city has no boat, or no dock reaches it</returns>
		internal static bool Prepare(Village village)
		{
			int biome = VillageCooking.VillageBiome(village);
			if (!VillageDocks.MaterialsOf(biome, out VillageDocks.Materials _) || ZoneSystem.instance == null || WorldGenerator.instance == null)
			{
				return(false);
			}
			float water = ZoneSystem.instance.m_waterLevel;
			VillageDocks.Plan found = null;
			System.Func<string, Vector3, bool> fits = (string prefab, Vector3 spot) => VillageDocks.FindFor(prefab, spot, water, VillageShoreBoat.GroundHeight, village.DistanceOutside, out found);
			if (!VillageShoreBoat.FindSpot(village.Middle, village.Radius, village.DistanceOutside, biome, fits, out Vector3 _, out Vector3 _, out string boat) || found == null)
			{
				Plugin.Log.LogInfo("City: no dock reaches a boat by the city at " + village.Farm.ToString("F0"));
				return(false);
			}
			found.Boat = boat;
			VillageDocks.Write(village.Zdo, found);
			Plugin.Log.LogInfo("City: planned a " + found.Length.ToString("F0") + "m dock from " + found.Landing.ToString("F0") + " out to the " + boat + " of the city at " + village.Farm.ToString("F0"));
			return(true);
		}

		/// <summary>
		/// Checks whether the ground between a city's gate and its dock has finished loading, so its path can be found
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="dock">Its dock</param>
		/// <returns>True when it has, or when the city's plan can't be made</returns>
		internal static bool Loaded(Village village, VillageDocks.Plan dock)
		{
			if (!PathEnds(village, dock, out Vector3 bridge, out Vector3 _))
			{
				return(true);
			}
			float length = Utils.DistanceXZ(bridge, dock.Landing);
			for (float along = 0f; along < length + LoadStep; along += LoadStep)
			{
				if (!VillageRespawn.ZoneSettled(Vector3.Lerp(bridge, dock.Landing, Mathf.Min(1f, along / Mathf.Max(length, 0.01f)))))
				{
					return(false);
				}
			}
			return(true);
		}

		/// <summary>
		/// Finds and paves the stone path from the moat's outer side at the gate nearest a city's dock down to where the
		/// dock meets the land, clearing the clutter off it
		/// </summary>
		/// <param name="village">The city, whose anchor this client owns</param>
		/// <param name="dock">Its dock, with the ground between it and the gate loaded (see Loaded)</param>
		internal static void LayPath(Village village, VillageDocks.Plan dock)
		{
			if (!PathEnds(village, dock, out Vector3 bridge, out Vector3 start))
			{
				return;
			}
			Vector3 min = Vector3.Min(start, dock.Landing) - new Vector3(Margin, 0f, Margin);
			Vector3 max = Vector3.Max(start, dock.Landing) + new Vector3(Margin, 0f, Margin);
			Vector3 anchor = village.Zdo.GetPosition();
			VillagePaths.Grid grid = new VillagePaths.Grid(min, max, anchor);
			List<VillagePaths.Blocker> blockers = VillagePaths.FindBlockers(min, max);
			grid.Mark(blockers);
			List<Vector3> leg = VillageDocks.FindLeg(grid, dock, new List<Vector3> { start }, start, anchor);
			if (leg == null)
			{
				return;
			}
			if (grid.WaterRuns(leg).Count > 0)
			{
				Plugin.Log.LogInfo("City: the only way from the gate to the dock at " + dock.Landing.ToString("F0") + " of the city at " + anchor.ToString("F0") + " runs through water, so it has no path");
				return;
			}
			bridge.y = VillageShoreBoat.GroundHeight(bridge.x, bridge.z);
			leg.Add(bridge);
			int cleared = VillagePaths.Clear(blockers, leg);
			int paved = Pave(leg);
			Plugin.Log.LogInfo("City: paved a stone path of " + paved + " square meters from the gate at " + bridge.ToString("F0") + " down to the dock at " + dock.Landing.ToString("F0") + " of the city at " + anchor.ToString("F0") + ", clearing " + cleared + " things off it");
		}

		/// <summary>
		/// Finds where the path from a city's gate down to its dock starts - the moat's outer side at the gate nearest
		/// where the dock meets the land, and the open ground just past it the path is found from
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="dock">Its dock</param>
		/// <param name="bridge">Set to the moat's outer side at the gate, where its drawbridge comes down</param>
		/// <param name="start">Set to the ground GateClear past it</param>
		/// <returns>False when the city's plan can't be made or it has no gates</returns>
		private static bool PathEnds(Village village, VillageDocks.Plan dock, out Vector3 bridge, out Vector3 start)
		{
			bridge = Vector3.zero;
			start = Vector3.zero;
			CityPlan plan = CityBuilder.PlanOf(village.Zdo);
			if (plan == null || plan.Walls.Gates.Length == 0)
			{
				return(false);
			}
			Vector3 anchor = village.Zdo.GetPosition();
			Vector2 landing = new Vector2(dock.Landing.x - anchor.x, dock.Landing.z - anchor.z);
			int gate = NearestGate(plan.Walls, plan.MoatTo, landing);
			Vector2 side = Outward(plan.Walls, plan.Walls.Gates[gate]);
			Vector2 bank = plan.Walls.Gates[gate] + side * plan.MoatTo;
			Vector2 open = bank + side * GateClear;
			bridge = anchor + new Vector3(bank.x, 0f, bank.y);
			start = anchor + new Vector3(open.x, 0f, open.y);
			start.y = VillageShoreBoat.GroundHeight(start.x, start.z);
			return(true);
		}

		/// <summary>
		/// Finds the gate whose drawbridge comes down nearest a point - the moat's outer side in front of it
		/// </summary>
		/// <param name="walls">The city's walls, with at least one gate</param>
		/// <param name="moatTo">How far past the walls' line the moat's outer side lies, in meters</param>
		/// <param name="point">The point, in the city's coordinates</param>
		/// <returns>The gate's index into walls.Gates</returns>
		internal static int NearestGate(CityWalls.Plan walls, float moatTo, Vector2 point)
		{
			int best = 0;
			float nearest = float.MaxValue;
			for (int i = 0; i < walls.Gates.Length; i++)
			{
				float distance = Vector2.Distance(walls.Gates[i] + Outward(walls, walls.Gates[i]) * moatTo, point);
				if (distance < nearest)
				{
					nearest = distance;
					best = i;
				}
			}
			return(best);
		}

		/// <summary>
		/// Gets the way out of the city through a gate, square to its side of the walls
		/// </summary>
		/// <param name="walls">The city's walls</param>
		/// <param name="gate">Where the gate's opening is</param>
		/// <returns>The way out</returns>
		private static Vector2 Outward(CityWalls.Plan walls, Vector2 gate)
		{
			return(CityLayout.Sides[CityFarms.GateSide(walls, gate)]);
		}

		/// <summary>
		/// Checks whether a point lies within a distance of a path, seen from above
		/// </summary>
		/// <param name="point">The point</param>
		/// <param name="path">The path's points, in order</param>
		/// <param name="reach">The distance, in meters</param>
		/// <returns>True when it does</returns>
		internal static bool OnPath(Vector2 point, List<Vector2> path, float reach)
		{
			if (path.Count == 1)
			{
				return((path[0] - point).sqrMagnitude <= reach * reach);
			}
			for (int i = 1; i < path.Count; i++)
			{
				if (CityPlan.NearSegment(point, path[i - 1], path[i], reach))
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Paves the ground within PathHalf of a path with stone, the way the city's roads are painted, leaving out the
		/// ground under water and clearing the grass off it
		/// </summary>
		/// <param name="path">The path's points</param>
		/// <returns>How many square meters were paved</returns>
		private static int Pave(List<Vector3> path)
		{
			if (path.Count == 0)
			{
				return(0);
			}
			List<Vector2> flat = path.ConvertAll((Vector3 point) => new Vector2(point.x, point.z));
			Rect bounds = Rect.MinMaxRect(flat[0].x, flat[0].y, flat[0].x, flat[0].y);
			foreach (Vector2 point in flat)
			{
				bounds.xMin = Mathf.Min(bounds.xMin, point.x - PathHalf);
				bounds.yMin = Mathf.Min(bounds.yMin, point.y - PathHalf);
				bounds.xMax = Mathf.Max(bounds.xMax, point.x + PathHalf);
				bounds.yMax = Mathf.Max(bounds.yMax, point.y + PathHalf);
			}
			Vector3 middle = new Vector3(bounds.center.x, 0f, bounds.center.y);
			float radius = bounds.size.magnitude / 2f;
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(middle, radius, maps);
			float water = ZoneSystem.instance.m_waterLevel;
			Color paved = Heightmap.m_paintMaskPaved;
			int painted = 0;
			foreach (Heightmap map in maps)
			{
				int size = map.m_width + 1;
				int half = (map.m_width + 1) / 2;
				List<int> cells = new List<int>();
				for (int row = 0; row < size; row++)
				{
					for (int column = 0; column < size; column++)
					{
						Vector2 spot = CityPlan.CellSpot(map.transform.position, Vector3.zero, half, map.m_scale, row, column);
						if (bounds.Contains(spot) && OnPath(spot, flat, PathHalf) && VillageShoreBoat.GroundHeight(spot.x, spot.y) >= water)
						{
							cells.Add(row * size + column);
						}
					}
				}
				if (cells.Count == 0)
				{
					continue;
				}
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					continue;
				}
				terrain.m_nview.ClaimOwnership();
				foreach (int index in cells)
				{
					Color paint = terrain.m_paintMask[index];
					paint.r = paved.r;
					paint.g = paved.g;
					paint.b = paved.b;
					terrain.m_paintMask[index] = paint;
					terrain.m_modifiedPaint[index] = true;
				}
				painted += cells.Count;
				terrain.Save();
				// Only the paint changed, so the heightmap is repainted without rebuilding its mesh and collider
				map.Poke(0, true);
			}
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(middle, radius);
			}
			return(painted);
		}
	}
}
