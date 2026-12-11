using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Finds where a traveler's wolf visiting a city lies down - a spot on the floor of the farmhouse of the farm it keeps
	/// to (see TravelerPet), clear of its walls and furniture, under its roof and in its room, as far as it can be from
	/// the farmhouse's doors and from what the city's vikings use there - its chests, crafting stations, fires and beds -
	/// so it lies out of their way, facing the nearest door
	/// </summary>
	internal static class WolfDen
	{
		/// <summary>
		/// How far apart the spots tried are, and how far in from the farmhouse's footprint they start, in meters
		/// </summary>
		private const float Step = 0.5f;
		private const float Inset = 0.75f;

		/// <summary>
		/// How far above the farmhouse's ground its floor can be, and how far above that the floor is looked for from, in
		/// meters
		/// </summary>
		private const float FloorRise = 2f;
		private const float LookAbove = 1f;

		/// <summary>
		/// How far around a spot the wolf's body needs to be clear of pieces, and how high above the floor the middle of
		/// that is, in meters
		/// </summary>
		private const float BodyClear = 0.7f;
		private const float BodyHeight = 0.8f;

		/// <summary>
		/// How far up a roof over a spot is looked for, how far a spot's floor can be from the farmhouse's floor, and how far
		/// from a spot the navmesh under it can be, in meters
		/// </summary>
		private const float RoofReach = 8f;
		private const float FloorMatch = 0.2f;
		private const float NavmeshReach = 0.5f;

		/// <summary>
		/// How finely floor heights are sorted when the farmhouse's floor is picked out from them, in steps per meter
		/// </summary>
		private const float FloorBins = 10f;

		/// <summary>
		/// The layer mask of building pieces, looked up the first time
		/// </summary>
		private static int pieceMask;

		/// <summary>
		/// Finds the spot a wolf lies in the farmhouse of one of a city's farms, and the way it faces there
		/// </summary>
		/// <param name="village">The city</param>
		/// <param name="farmIndex">The farm, by its index in the city's plan</param>
		/// <param name="agent">The wolf's kind of agent, for the navmesh under the spot</param>
		/// <param name="spot">Set to the spot</param>
		/// <param name="yaw">Set to the way it faces there, in degrees about the vertical</param>
		/// <returns>False when the farm has no farmhouse, or the farmhouse isn't loaded or has no clear floor in its room</returns>
		internal static bool Find(Village village, int farmIndex, Pathfinding.AgentType agent, out Vector3 spot, out float yaw)
		{
			spot = Vector3.zero;
			yaw = 0f;
			CityPlan plan = ((village != null && village.IsCity()) ? CityBuilder.PlanOf(village.Zdo) : null);
			if (plan == null || farmIndex < 0 || farmIndex >= plan.Farms.Count)
			{
				return(false);
			}
			CityFarms.Thing house = plan.Farms[farmIndex].Things.Find((CityFarms.Thing thing) => thing.Kind == CityFarms.Kind.Farmhouse);
			if (house == null)
			{
				return(false);
			}
			if (pieceMask == 0)
			{
				pieceMask = LayerMask.GetMask("piece");
			}
			Vector3 anchor = village.Zdo.GetPosition();
			float ground = village.Zdo.GetFloat(CityAnchor.LevelKey, anchor.y) + house.Level;
			Vector2 min = new Vector2(anchor.x, anchor.z) + house.Box.Min;
			Vector2 max = new Vector2(anchor.x, anchor.z) + house.Box.Max;
			List<Vector3> floors = new List<Vector3>();
			for (float x = min.x + Inset; x <= max.x - Inset; x += Step)
			{
				for (float z = min.y + Inset; z <= max.y - Inset; z += Step)
				{
					Vector3 from = new Vector3(x, ground + FloorRise + LookAbove, z);
					if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, FloorRise + LookAbove + 0.5f, pieceMask))
					{
						floors.Add(hit.point);
					}
				}
			}
			if (!FloorHeight(floors.ConvertAll((Vector3 point) => point.y), out float floor))
			{
				return(false);
			}
			List<Vector3> spots = new List<Vector3>();
			foreach (Vector3 point in floors)
			{
				if (Mathf.Abs(point.y - floor) <= FloorMatch && Physics.Raycast(point + Vector3.up * 0.3f, Vector3.up, RoofReach, pieceMask) && !Physics.CheckSphere(point + Vector3.up * BodyHeight, BodyClear, pieceMask))
				{
					spots.Add(point);
				}
			}
			Vector2 middle = (min + max) / 2f;
			List<Vector3> used = new List<Vector3>();
			List<Vector3> doors = new List<Vector3>();
			FindUsed(new Vector3(middle.x, floor, middle.y), (max - min).magnitude / 2f + 1f, used, doors);
			List<int> order = Rank(spots, used);
			foreach (int index in order)
			{
				// Spots on the porch or in the doorway, under the roof but outside the room, don't count
				if (!VikingDoors.InRoom(spots[index]) || !NavmeshPoints.FindValidPoint(out Vector3 onNavmesh, spots[index], NavmeshReach, agent))
				{
					continue;
				}
				spot = onNavmesh;
				yaw = FaceNearest(spot, doors);
				return(true);
			}
			return(false);
		}

		/// <summary>
		/// Finds the pieces around a farmhouse its vikings use or walk through - its doors, chests, crafting stations, fires
		/// and beds - each noted once
		/// </summary>
		/// <param name="middle">The farmhouse's middle, on its floor</param>
		/// <param name="reach">How far from its middle to look, in meters</param>
		/// <param name="used">Given where each used piece stands, its doors among them by their doorways' middles</param>
		/// <param name="doors">Given where the middle of each door's doorway stands (see VikingDoors.DoorwayMiddle)</param>
		private static void FindUsed(Vector3 middle, float reach, List<Vector3> used, List<Vector3> doors)
		{
			HashSet<Component> seen = new HashSet<Component>();
			foreach (Collider collider in Physics.OverlapSphere(middle, reach, pieceMask))
			{
				Door door = collider.GetComponentInParent<Door>();
				Component piece = ((door != null) ? door : collider.GetComponentInParent<Container>());
				piece = ((piece != null) ? piece : collider.GetComponentInParent<CraftingStation>());
				piece = ((piece != null) ? piece : collider.GetComponentInParent<Fireplace>());
				piece = ((piece != null) ? piece : collider.GetComponentInParent<Bed>());
				if (piece == null || !seen.Add(piece))
				{
					continue;
				}
				if (door == null)
				{
					used.Add(piece.transform.position);
					continue;
				}
				Vector3 doorway = VikingDoors.DoorwayMiddle(door);
				used.Add(doorway);
				doors.Add(doorway);
			}
		}

		/// <summary>
		/// Picks out a farmhouse's floor from the heights found under its footprint - the height found most often, the
		/// lowest of those tied, since its chests' and benches' tops each take up less of it
		/// </summary>
		/// <param name="heights">The heights found</param>
		/// <param name="floor">Set to the floor's height</param>
		/// <returns>False when there are no heights</returns>
		internal static bool FloorHeight(List<float> heights, out float floor)
		{
			floor = 0f;
			Dictionary<int, int> counts = new Dictionary<int, int>();
			foreach (float height in heights)
			{
				int bin = Mathf.RoundToInt(height * FloorBins);
				counts[bin] = (counts.TryGetValue(bin, out int count) ? count : 0) + 1;
			}
			int best = 0;
			int bestCount = 0;
			foreach (KeyValuePair<int, int> entry in counts)
			{
				if (entry.Value > bestCount || (entry.Value == bestCount && entry.Key < best))
				{
					best = entry.Key;
					bestCount = entry.Value;
				}
			}
			if (bestCount == 0)
			{
				return(false);
			}
			floor = best / FloorBins;
			return(true);
		}

		/// <summary>
		/// Orders the spots a wolf could lie at from best to worst - farthest from the nearest piece the vikings use first,
		/// across the ground, and in the order given when tied
		/// </summary>
		/// <param name="spots">The spots</param>
		/// <param name="used">Where each piece the vikings use stands</param>
		/// <returns>The spots' indexes, best first</returns>
		internal static List<int> Rank(List<Vector3> spots, List<Vector3> used)
		{
			List<float> scores = spots.ConvertAll((Vector3 spot) => Clearance(spot, used));
			List<int> order = new List<int>();
			for (int i = 0; i < spots.Count; i++)
			{
				order.Add(i);
			}
			order.Sort((int a, int b) => ((scores[a] != scores[b]) ? scores[b].CompareTo(scores[a]) : a.CompareTo(b)));
			return(order);
		}

		/// <summary>
		/// Measures how far a spot is from the nearest of some points, across the ground
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="points">The points</param>
		/// <returns>The distance, in meters, or float.MaxValue with no points</returns>
		internal static float Clearance(Vector3 spot, List<Vector3> points)
		{
			float nearest = float.MaxValue;
			foreach (Vector3 point in points)
			{
				nearest = Mathf.Min(nearest, new Vector2(point.x - spot.x, point.z - spot.z).magnitude);
			}
			return(nearest);
		}

		/// <summary>
		/// Works out the way to face from a spot toward the nearest of some doors
		/// </summary>
		/// <param name="spot">The spot</param>
		/// <param name="doors">Where each door stands</param>
		/// <returns>The yaw, in degrees about the vertical the way Unity measures it, or 0 with no doors</returns>
		internal static float FaceNearest(Vector3 spot, List<Vector3> doors)
		{
			Vector3 nearest = spot;
			float nearestDistance = float.MaxValue;
			foreach (Vector3 door in doors)
			{
				float distance = new Vector2(door.x - spot.x, door.z - spot.z).magnitude;
				if (distance < nearestDistance)
				{
					nearest = door;
					nearestDistance = distance;
				}
			}
			if (nearestDistance == float.MaxValue || nearestDistance < 0.01f)
			{
				return(0f);
			}
			return(Mathf.Atan2(nearest.x - spot.x, nearest.z - spot.z) * Mathf.Rad2Deg);
		}
	}
}
