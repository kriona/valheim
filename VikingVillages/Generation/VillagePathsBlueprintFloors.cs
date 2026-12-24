using System.Collections.Generic;
using Kriona.Ground;
using UnityEngine;

namespace VikingVillages
{
	/// <summary>
	/// Setting a village's blueprint buildings on the ground - their lowest floors (see BlueprintPlan.GroundFloors)
	/// leveled to and cleared under, and the ground around them and in front of their doors fitted to them, once the
	/// ground around the village is loaded
	/// </summary>
	internal static partial class VillagePaths
	{
		/// <summary>
		/// How far past a ground floor's edge the ground is leveled with its top, in meters, so the ground meets it flush
		/// all around and steps straight in through its doors
		/// </summary>
		internal const float FloorLevelMargin = 1f;

		/// <summary>
		/// The steepest the ground climbs or drops from the leveled ground around a ground floor back to the ground as it
		/// stands, as meters of rise for each meter out - about 27 degrees - so the leveled ground ends in a gentle bank
		/// rather than a step
		/// </summary>
		internal const float FloorBankSlope = 0.5f;

		/// <summary>
		/// How many times the creases where the banks and ramps around a blueprint building start and stop are rounded
		/// off (see Grid.SoftenCreases)
		/// </summary>
		internal const int CreasePasses = 2;

		/// <summary>
		/// The steepest the ground in front of a blueprint building's door climbs or drops to its floor, as meters of
		/// rise for each meter out - about 14 degrees - and how far either side of the door's middle it's that gentle, in
		/// meters, banking back to the ground past that no steeper than FloorBankSlope
		/// </summary>
		internal const float DoorRampSlope = 0.25f;
		internal const float DoorRampHalfWidth = 1.5f;

		/// <summary>
		/// How far a door's bottom can stand above or below a ground floor's top to open from it, and how far out from
		/// the door its inside and outside are looked for, past the wall, in meters
		/// </summary>
		private const float DoorFloorGap = 0.5f;
		private const float DoorClear = 1.5f;

		/// <summary>
		/// How close to a ground floor, seen from above, a spot is to count as under it, in meters
		/// </summary>
		internal const float UnderTolerance = 0.01f;

		/// <summary>
		/// A ground floor of a village's blueprint building - the space its solid colliders take up, the colliders, the
		/// building it's in, the height the ground around it meets it at, and for a building that keeps room under its
		/// floors, like a Mountains house clear of the snow, whether it does and the height the ground under it is dug to
		/// (see VillageBlueprints.HouseGround)
		/// </summary>
		internal class GroundFloor
		{
			public Bounds Bounds;
			public List<Collider> Colliders = new List<Collider>();
			public House House;
			public float Level;
			public bool RoomUnder;
			public float Under;

			/// <summary>
			/// Gets how far a spot lies outside the floor, seen from above - by its colliders' own shapes, so a floor
			/// turned at an angle counts only the ground it covers
			/// </summary>
			/// <param name="point">The spot</param>
			/// <returns>The distance, in meters, 0 under the floor, or float.MaxValue once the floor is gone</returns>
			public virtual float Outside(Vector3 point)
			{
				float least = float.MaxValue;
				foreach (Collider collider in Colliders)
				{
					if (collider == null)
					{
						continue;
					}
					Bounds bounds = collider.bounds;
					Vector3 probe = new Vector3(point.x, bounds.center.y, point.z);
					// Only a convex mesh can be measured to, so a concave one goes by its box
					MeshCollider mesh = collider as MeshCollider;
					Vector3 closest = ((mesh != null && !mesh.convex) ? bounds.ClosestPoint(probe) : collider.ClosestPoint(probe));
					least = Mathf.Min(least, Utils.DistanceXZ(probe, closest));
				}
				return(least);
			}

			/// <summary>
			/// Checks whether a spot lies within a reach of the floor's box, seen from above
			/// </summary>
			/// <param name="point">The spot</param>
			/// <param name="reach">The reach, in meters</param>
			/// <returns>True when it does</returns>
			public bool Near(Vector3 point, float reach)
			{
				return(point.x >= Bounds.min.x - reach && point.x <= Bounds.max.x + reach && point.z >= Bounds.min.z - reach && point.z <= Bounds.max.z + reach);
			}

			/// <summary>
			/// Gets how far a spot lies outside the floor's box, seen from above, which is never farther than it lies
			/// outside the floor itself (see Outside)
			/// </summary>
			/// <param name="point">The spot</param>
			/// <returns>The distance, in meters, or 0 inside the box</returns>
			public float OutsideBox(Vector3 point)
			{
				Vector3 min = Bounds.min;
				Vector3 max = Bounds.max;
				float x = Mathf.Max(0f, Mathf.Max(min.x - point.x, point.x - max.x));
				float z = Mathf.Max(0f, Mathf.Max(min.z - point.z, point.z - max.z));
				return(Mathf.Sqrt(x * x + z * z));
			}
		}

		/// <summary>
		/// A village's blueprint building with its ground floors - their places in the village's list of floors, in
		/// order, the box they all lie in, seen from above, and the lowest and highest the ground meets any of them at
		/// (see GroundFloor.Level)
		/// </summary>
		internal class FlooredBuilding
		{
			public House House;
			public List<int> Floors = new List<int>();
			public Vector2 Min = new Vector2(float.MaxValue, float.MaxValue);
			public Vector2 Max = new Vector2(float.MinValue, float.MinValue);
			public float Low = float.MaxValue;
			public float High = float.MinValue;

			/// <summary>
			/// Groups a village's ground floors by the building they're in
			/// </summary>
			/// <param name="floors">The floors</param>
			/// <returns>The buildings, in the order their first floors come</returns>
			public static List<FlooredBuilding> Group(List<GroundFloor> floors)
			{
				List<FlooredBuilding> buildings = new List<FlooredBuilding>();
				for (int f = 0; f < floors.Count; f++)
				{
					GroundFloor floor = floors[f];
					FlooredBuilding building = buildings.Find((FlooredBuilding known) => known.House.Center == floor.House.Center);
					if (building == null)
					{
						building = new FlooredBuilding { House = floor.House };
						buildings.Add(building);
					}
					building.Floors.Add(f);
					building.Min = Vector2.Min(building.Min, new Vector2(floor.Bounds.min.x, floor.Bounds.min.z));
					building.Max = Vector2.Max(building.Max, new Vector2(floor.Bounds.max.x, floor.Bounds.max.z));
					building.Low = Mathf.Min(building.Low, floor.Level);
					building.High = Mathf.Max(building.High, floor.Level);
				}
				return(buildings);
			}

			/// <summary>
			/// Checks whether a spot lies within a reach of the box the floors lie in, seen from above
			/// </summary>
			/// <param name="point">The spot</param>
			/// <param name="reach">The reach, in meters</param>
			/// <returns>True when it does</returns>
			public bool Near(Vector3 point, float reach)
			{
				return(point.x >= Min.x - reach && point.x <= Max.x + reach && point.z >= Min.y - reach && point.z <= Max.y + reach);
			}
		}

		/// <summary>
		/// How far a spot lies outside each of a village's ground floors, for a spot at a time. Measuring to a floor's
		/// colliders is slow, so each is only measured when it's asked for, and Least tells whether it needs to be
		/// </summary>
		internal class FloorDistances
		{
			/// <summary>
			/// How much closer than its box a floor is taken to be, in meters, so rounding never puts the box farther off
			/// than the floor
			/// </summary>
			private const float BoxSlack = 0.05f;

			private readonly List<GroundFloor> floors;
			private readonly List<FlooredBuilding> buildings;
			private readonly float reach;
			private readonly float[] least;
			private readonly float[] outside;
			private Vector3 point;

			/// <summary>
			/// Makes the distances, for no spot yet (see MoveTo)
			/// </summary>
			/// <param name="floors">The village's ground floors</param>
			/// <param name="buildings">The buildings they're in</param>
			/// <param name="reach">How far from a floor's box a spot can be and still be measured to it, in meters</param>
			public FloorDistances(List<GroundFloor> floors, List<FlooredBuilding> buildings, float reach)
			{
				this.floors = floors;
				this.buildings = buildings;
				this.reach = reach;
				least = new float[floors.Count];
				outside = new float[floors.Count];
			}

			/// <summary>
			/// Takes up another spot
			/// </summary>
			/// <param name="spot">The spot</param>
			/// <returns>True when any floor is within reach of it</returns>
			public bool MoveTo(Vector3 spot)
			{
				point = spot;
				bool any = false;
				foreach (FlooredBuilding building in buildings)
				{
					bool near = building.Near(spot, reach + BoxSlack);
					foreach (int f in building.Floors)
					{
						if (near && floors[f].Near(spot, reach))
						{
							least[f] = floors[f].OutsideBox(spot) - BoxSlack;
							outside[f] = -1f;
							any = true;
						}
						else
						{
							least[f] = float.MaxValue;
							outside[f] = float.MaxValue;
						}
					}
				}
				return(any);
			}

			/// <summary>
			/// Gets the least the spot can lie outside a floor, by the floor's box, without measuring to it
			/// </summary>
			/// <param name="f">The floor's place in the list</param>
			/// <returns>The distance, in meters - below 0 in the box, or float.MaxValue out of reach of it</returns>
			public float Least(int f)
			{
				return(least[f]);
			}

			/// <summary>
			/// Gets how far the spot lies outside a floor (see GroundFloor.Outside), measured the first time it's asked for
			/// </summary>
			/// <param name="f">The floor's place in the list</param>
			/// <returns>The distance, in meters, or float.MaxValue out of reach of it</returns>
			public float Outside(int f)
			{
				if (outside[f] < 0f)
				{
					outside[f] = floors[f].Outside(point);
				}
				return(outside[f]);
			}
		}

		/// <summary>
		/// A door of a village's blueprint building that opens from a ground floor to the outside - the middle of its
		/// doorway, at the height the ground meets the floor at (see GroundFloor.Level), and which way is out, across the
		/// ground
		/// </summary>
		internal struct FloorDoor
		{
			public Vector3 Position;
			public Vector3 Out;
		}

		/// <summary>
		/// A raised blueprint building, like a Swamp house on stilts, and the lowest and highest the ground under it can
		/// be - just over its stilts' feet, and RaisedClearance under its lowest floor (see FindRaisedGrounds)
		/// </summary>
		internal struct RaisedGround
		{
			public House House;
			public float Low;
			public float High;
		}

		/// <summary>
		/// How far past a raised blueprint building's footprint the ground is kept between its stilts' feet and its floor,
		/// in meters, so its ladders stand on it too, banking back to the ground past that no steeper than FloorBankSlope
		/// </summary>
		internal const float RaisedLevelMargin = 1f;

		/// <summary>
		/// How far up a raised blueprint building's stilts the ground is raised, so it holds them up, in meters
		/// </summary>
		private const float GroundIntoStilts = 0.1f;

		/// <summary>
		/// How far up into a ground floor's underside the ground is raised, so it holds the floor up, in meters - at most
		/// half the floor's thickness, so no dirt shows through it
		/// </summary>
		internal const float GroundIntoFloor = 0.1f;

		/// <summary>
		/// How far past a ground floor's edge, and how far below and above it, what stands under it is cleared, in meters
		/// </summary>
		private const float ClearMargin = 0.25f;
		private const float ClearBelow = 3f;
		private const float ClearAbove = 2f;

		/// <summary>
		/// How far past a ground floor's edge the world's trees, logs, bushes and pickables are cleared from around it,
		/// leaving its rocks and the grass, in meters
		/// </summary>
		private const float BrushMargin = 2f;

		/// <summary>
		/// Finds the ground floors of a village's blueprint buildings (see BlueprintPlan.GroundFloors) - none for a raised
		/// one, like a Swamp house on stilts (see VillageBlueprints.IsRaisedHouse)
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="blockers">The objects around the village</param>
		/// <returns>The floors</returns>
		private static List<GroundFloor> FindGroundFloors(ZDO zdo, List<House> houses, List<Blocker> blockers)
		{
			List<GroundFloor> floors = new List<GroundFloor>();
			foreach (House house in houses)
			{
				if (!VillageBlueprints.IsBlueprintHouse(zdo, house) || VillageBlueprints.IsRaisedHouse(zdo, house))
				{
					continue;
				}
				bool roomUnder = VillageBlueprints.HouseGround(zdo, house, out float under);
				List<GroundFloor> found = new List<GroundFloor>();
				foreach (Blocker blocker in blockers)
				{
					if (!blocker.Structure || blocker.View == null || !blocker.View.IsValid() || !BlueprintPlan.IsFloor(Utils.GetPrefabName(blocker.View.gameObject)) || !Village.InHouse(house, blocker.Center, 1f) || !SolidBounds(blocker, out Bounds bounds))
					{
						continue;
					}
					found.Add(new GroundFloor { Bounds = bounds, Colliders = blocker.Colliders.FindAll((Collider collider) => collider != null), House = house, Level = FloorLevel(Utils.GetPrefabName(blocker.View.gameObject), bounds.min.y, bounds.max.y), RoomUnder = roomUnder, Under = under });
				}
				foreach (int index in BlueprintPlan.GroundFloors(found.ConvertAll((GroundFloor floor) => floor.Bounds.min.y)))
				{
					floors.Add(found[index]);
				}
			}
			return(floors);
		}

		/// <summary>
		/// Works out the height the ground around a ground floor meets it at - GroundIntoFloor up its underside for a
		/// block floor, like a stone floor standing on the ground (see BlueprintPlan.BlockFloorDepth), and its top for any
		/// other floor, so the ground comes up flush with it
		/// </summary>
		/// <param name="prefab">The floor's prefab's name</param>
		/// <param name="bottom">The height of its underside</param>
		/// <param name="top">The height of its top</param>
		/// <returns>The height</returns>
		internal static float FloorLevel(string prefab, float bottom, float top)
		{
			return((BlueprintPlan.BlockFloorDepth(prefab) > 0f) ? Mathf.Min(bottom + GroundIntoFloor, top) : top);
		}

		/// <summary>
		/// Finds the raised blueprint buildings of a village, like Swamp houses on stilts (see
		/// VillageBlueprints.IsRaisedHouse), with the band the ground under each is kept in - from GroundIntoStilts over
		/// BlueprintPlan.StiltDepth below its lowest floor, where its stilts' feet stand, to RaisedClearance under that
		/// floor
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="blockers">The objects around the village</param>
		/// <returns>The buildings</returns>
		private static List<RaisedGround> FindRaisedGrounds(ZDO zdo, List<House> houses, List<Blocker> blockers)
		{
			List<RaisedGround> raised = new List<RaisedGround>();
			foreach (House house in houses)
			{
				if (!VillageBlueprints.IsBlueprintHouse(zdo, house) || !VillageBlueprints.IsRaisedHouse(zdo, house))
				{
					continue;
				}
				float floor = float.MaxValue;
				foreach (Blocker blocker in blockers)
				{
					if (blocker.Structure && blocker.View != null && blocker.View.IsValid() && BlueprintPlan.IsFloor(Utils.GetPrefabName(blocker.View.gameObject)) && Village.InHouse(house, blocker.Center, 1f))
					{
						floor = Mathf.Min(floor, blocker.View.transform.position.y);
					}
				}
				if (floor == float.MaxValue)
				{
					continue;
				}
				raised.Add(new RaisedGround { House = house, Low = floor - BlueprintPlan.StiltDepth + GroundIntoStilts, High = floor - BlueprintPlan.RaisedClearance });
			}
			return(raised);
		}

		/// <summary>
		/// Finds the doors of a village's blueprint buildings that open from a ground floor to the outside - standing at
		/// a floor's edge, level with its top, with a floor on one side of them and none on the other
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="blockers">The objects around the village</param>
		/// <param name="floors">The buildings' ground floors</param>
		/// <returns>The doors</returns>
		private static List<FloorDoor> FindFloorDoors(ZDO zdo, List<House> houses, List<Blocker> blockers, List<GroundFloor> floors)
		{
			List<FloorDoor> doors = new List<FloorDoor>();
			foreach (Blocker blocker in blockers)
			{
				if (blocker.View == null || !blocker.View.IsValid() || blocker.View.GetComponent<Door>() == null || !houses.Exists((House house) => VillageBlueprints.IsBlueprintHouse(zdo, house) && Village.InHouse(house, blocker.Center, 1f)) || !SolidBounds(blocker, out Bounds bounds))
				{
					continue;
				}
				Vector3 middle = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
				float top = float.NaN;
				float level = float.NaN;
				foreach (GroundFloor floor in floors)
				{
					float gap = Mathf.Abs(floor.Bounds.max.y - middle.y);
					if (gap <= DoorFloorGap && floor.Near(middle, FloorLevelMargin) && floor.Outside(middle) <= FloorLevelMargin && (float.IsNaN(top) || gap < Mathf.Abs(top - middle.y)))
					{
						top = floor.Bounds.max.y;
						level = floor.Level;
					}
				}
				Vector3 axis = blocker.View.transform.forward;
				axis.y = 0f;
				if (float.IsNaN(top) || axis.sqrMagnitude < 0.01f)
				{
					continue;
				}
				axis.Normalize();
				// A door between two rooms has floor on both sides, and one standing free has none
				bool front = UnderGroundFloor(floors, middle + axis * DoorClear);
				bool back = UnderGroundFloor(floors, middle - axis * DoorClear);
				if (front == back)
				{
					continue;
				}
				doors.Add(new FloorDoor { Position = new Vector3(middle.x, level, middle.z), Out = (front ? -axis : axis) });
			}
			return(doors);
		}

		/// <summary>
		/// Checks whether a spot lies under one of the ground floors, seen from above
		/// </summary>
		/// <param name="floors">The floors</param>
		/// <param name="point">The spot</param>
		/// <returns>True when it does</returns>
		private static bool UnderGroundFloor(List<GroundFloor> floors, Vector3 point)
		{
			foreach (GroundFloor floor in floors)
			{
				if (floor.Near(point, UnderTolerance) && floor.Outside(point) <= UnderTolerance)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Picks out the objects around a village that aren't part of its blueprint buildings, whose ground the fitting
		/// to the buildings' floors leaves alone (see Grid.FitToFloors)
		/// </summary>
		/// <param name="zdo">The farm generator's ZDO</param>
		/// <param name="houses">The village's houses</param>
		/// <param name="blockers">The objects around the village</param>
		/// <returns>The objects</returns>
		private static List<Blocker> OutsideBlueprints(ZDO zdo, List<House> houses, List<Blocker> blockers)
		{
			List<House> blueprints = houses.FindAll((House house) => VillageBlueprints.IsBlueprintHouse(zdo, house));
			return(blockers.FindAll((Blocker blocker) => !blueprints.Exists((House house) => Village.InHouse(house, blocker.Center, 1f))));
		}

		/// <summary>
		/// Sets a village's blueprint buildings on the ground - clearing the trees, rocks, pickables and the rest of the
		/// world's growth under their ground floors, and any building piece there that's neither the village's nor a
		/// player's, then leveling the ground under each to just inside its underside, the way a level operation does
		/// </summary>
		/// <remarks>
		/// Each zone's terrain is changed through its own terrain compiler, which this client takes over so it can save
		/// the change for everyone, as Reshape does. The ground around the floors is fitted to them with the rest of the
		/// village's ground (see Grid.FitToFloors), and the ground under them is painted with the rest of the village's
		/// floors (see PaintFloors)
		/// </remarks>
		/// <param name="floors">The buildings' ground floors</param>
		/// <returns>How many floors it set on the ground</returns>
		private static int LevelBlueprintFloors(List<GroundFloor> floors)
		{
			if (floors.Count == 0)
			{
				return(0);
			}
			ClearUnderFloors(floors.ConvertAll((GroundFloor floor) => floor.Bounds));
			layingParts?.Lap("clearing under the blueprint floors");
			LevelUnderFloors(floors);
			return(floors.Count);
		}

		/// <summary>
		/// Gets the space a building piece's solid colliders take up
		/// </summary>
		/// <param name="blocker">The piece</param>
		/// <param name="bounds">Set to the space, in the world</param>
		/// <returns>False when it has no solid colliders</returns>
		private static bool SolidBounds(Blocker blocker, out Bounds bounds)
		{
			bounds = new Bounds();
			bool any = false;
			if (blocker.Colliders == null)
			{
				return(false);
			}
			foreach (Collider collider in blocker.Colliders)
			{
				if (collider == null)
				{
					continue;
				}
				if (any)
				{
					bounds.Encapsulate(collider.bounds);
				}
				else
				{
					bounds = collider.bounds;
					any = true;
				}
			}
			return(any);
		}

		/// <summary>
		/// Checks whether a spot lies under one of the ground floors, seen from above, within a margin and a height
		/// below and above them
		/// </summary>
		/// <param name="floors">The floors' spaces</param>
		/// <param name="point">The spot</param>
		/// <param name="margin">How far past a floor's edge counts, in meters</param>
		/// <param name="below">How far below a floor's underside counts, in meters</param>
		/// <param name="above">How far above its top counts, in meters</param>
		/// <returns>True when it does</returns>
		private static bool UnderFloor(List<Bounds> floors, Vector3 point, float margin, float below, float above)
		{
			foreach (Bounds floor in floors)
			{
				if (point.x >= floor.min.x - margin && point.x <= floor.max.x + margin && point.z >= floor.min.z - margin && point.z <= floor.max.z + margin && point.y >= floor.min.y - below && point.y <= floor.max.y + above)
				{
					return(true);
				}
			}
			return(false);
		}

		/// <summary>
		/// Takes away what stands under the ground floors - the world's trees, rocks, logs, bushes and pickables, but for
		/// the oaks the village is built around, and building pieces that are neither the village's own (see
		/// VillageRecords.MarkBuilt) nor a player's - and the world's trees, logs, bushes and pickables within
		/// BrushMargin of them, leaving creatures and dropped items
		/// </summary>
		/// <param name="floors">The floors' spaces</param>
		private static void ClearUnderFloors(List<Bounds> floors)
		{
			HashSet<int> wilds = WildPrefabs();
			List<ZNetView> cleared = new List<ZNetView>();
			foreach (ZNetView view in ZNetScene.instance.m_instances.Values)
			{
				if (view == null || !view.IsValid() || !UnderFloor(floors, view.transform.position, BrushMargin, ClearBelow, ClearAbove))
				{
					continue;
				}
				if (!UnderFloor(floors, view.transform.position, ClearMargin, ClearBelow, ClearAbove))
				{
					if (wilds.Contains(view.GetZDO().GetPrefab()) && !VillageOaks.IsOak(view.GetZDO().GetPrefab()) && IsBrush(view.gameObject))
					{
						cleared.Add(view);
					}
					continue;
				}
				GameObject target = view.gameObject;
				ZDO zdo = view.GetZDO();
				if (target.GetComponent<Character>() != null || target.GetComponent<ItemDrop>() != null || target.GetComponent<TerrainComp>() != null || target.GetComponent<DungeonGenerator>() != null || target.GetComponent<LocationProxy>() != null || VillageOaks.IsOak(zdo.GetPrefab()))
				{
					continue;
				}
				bool piece = (target.GetComponent<Piece>() != null);
				bool wild = (wilds.Contains(zdo.GetPrefab()) || target.GetComponent<Pickable>() != null || target.GetComponent<PickableItem>() != null || target.GetComponent<TreeBase>() != null || target.GetComponent<TreeLog>() != null || target.GetComponent<MineRock>() != null || target.GetComponent<MineRock5>() != null || target.GetComponent<Destructible>() != null);
				if ((piece && !zdo.GetBool(VillageRecords.BuiltKey) && zdo.GetLong(ZDOVars.s_creator, 0L) == 0L) || (!piece && wild))
				{
					cleared.Add(view);
				}
			}
			foreach (ZNetView view in cleared)
			{
				view.ClaimOwnership();
				ZNetScene.instance.Destroy(view.gameObject);
			}
			if (cleared.Count > 0)
			{
				Plugin.Log.LogInfo("Cleared " + cleared.Count + " things from under the ground floors of the village's blueprint buildings");
			}
		}

		/// <summary>
		/// Checks whether something the world grew is a tree, log, bush or pickable, rather than a rock - a rock can't
		/// be chopped
		/// </summary>
		/// <param name="target">The object</param>
		/// <returns>True when it is</returns>
		private static bool IsBrush(GameObject target)
		{
			if (target.GetComponent<MineRock>() != null || target.GetComponent<MineRock5>() != null)
			{
				return(false);
			}
			if (target.GetComponent<Pickable>() != null || target.GetComponent<PickableItem>() != null || target.GetComponent<TreeBase>() != null || target.GetComponent<TreeLog>() != null)
			{
				return(true);
			}
			Destructible destructible = target.GetComponent<Destructible>();
			return(destructible != null && destructible.m_damages.m_chop != HitData.DamageModifier.Immune);
		}

		/// <summary>
		/// Levels the ground under the ground floors to just inside their undersides (see GroundIntoFloor), or for a
		/// building that keeps room under its floors, like a Mountains house clear of the snow, that far below them (see
		/// GroundFloor.Under), raising or digging it, each point once - to the lowest floor over it where two meet
		/// </summary>
		/// <param name="floors">The floors</param>
		private static void LevelUnderFloors(List<GroundFloor> floors)
		{
			Bounds all = floors[0].Bounds;
			foreach (GroundFloor floor in floors)
			{
				all.Encapsulate(floor.Bounds);
			}
			float radius = Mathf.Max(all.extents.x, all.extents.z) * 1.5f + 1f;
			List<Heightmap> maps = new List<Heightmap>();
			Heightmap.FindHeightmap(all.center, radius, maps);
			int changed = 0;
			List<Heightmap> leveled = new List<Heightmap>();
			foreach (Heightmap map in maps)
			{
				TerrainComp terrain = map.GetAndCreateTerrainCompiler();
				if (terrain == null || !terrain.m_initialized || terrain.m_nview == null || !terrain.m_nview.IsValid())
				{
					continue;
				}
				int size = terrain.m_width + 1;
				Dictionary<int, float> targets = UnderFloorTargets(floors, map.transform.position, map.m_width / 2, map.m_scale, size);
				if (targets.Count == 0)
				{
					continue;
				}
				terrain.m_nview.ClaimOwnership();
				foreach (KeyValuePair<int, float> target in targets)
				{
					int index = target.Key;
					float height = map.GetHeight(index % size, index / size);
					terrain.m_levelDelta[index] = GroundRules.LevelDelta(terrain.m_levelDelta[index], terrain.m_smoothDelta[index], height, target.Value, out bool _);
					terrain.m_smoothDelta[index] = 0f;
					terrain.m_modifiedHeight[index] = true;
					changed++;
				}
				terrain.Save();
				leveled.Add(map);
			}
			layingParts?.Lap("leveling under the blueprint floors");
			foreach (Heightmap map in leveled)
			{
				map.Poke(0, false);
			}
			if (ClutterSystem.instance != null)
			{
				ClutterSystem.instance.ResetGrass(all.center, radius);
			}
			layingParts?.Lap("rebuilding the leveled ground");
			Plugin.Log.LogInfo("Leveled " + changed + " ground points under " + floors.Count + " ground floors of the village's blueprint buildings");
		}

		/// <summary>
		/// Works out the heights the points of a zone's ground under the ground floors are leveled to (see
		/// LevelUnderFloors), going over only the points in each floor's box
		/// </summary>
		/// <param name="floors">The floors</param>
		/// <param name="zone">The zone's middle, which the heights are measured from</param>
		/// <param name="half">Half the zone's columns of ground (see Heightmap.m_width)</param>
		/// <param name="scale">The zone's meters a column</param>
		/// <param name="size">How many points the zone has each way</param>
		/// <returns>Each point's height, by its place in the zone, row by row</returns>
		internal static Dictionary<int, float> UnderFloorTargets(List<GroundFloor> floors, Vector3 zone, int half, float scale, int size)
		{
			Dictionary<int, float> targets = new Dictionary<int, float>();
			foreach (GroundFloor floor in floors)
			{
				Vector3 min = floor.Bounds.min;
				Vector3 max = floor.Bounds.max;
				if (!GroundRules.PointSpan(min.x - UnderTolerance, max.x + UnderTolerance, zone.x, half, scale, size, out int firstColumn, out int lastColumn) || !GroundRules.PointSpan(min.z - UnderTolerance, max.z + UnderTolerance, zone.z, half, scale, size, out int firstRow, out int lastRow))
				{
					continue;
				}
				float target = (floor.RoomUnder ? floor.Under : min.y + Mathf.Min(GroundIntoFloor, floor.Bounds.size.y / 2f)) - zone.y;
				for (int i = firstRow; i <= lastRow; i++)
				{
					for (int j = firstColumn; j <= lastColumn; j++)
					{
						if (floor.Outside(zone + new Vector3(GroundRules.PointOffset(j, half, scale), 0f, GroundRules.PointOffset(i, half, scale))) > UnderTolerance)
						{
							continue;
						}
						int index = i * size + j;
						targets[index] = (targets.TryGetValue(index, out float had) ? Mathf.Min(had, target) : target);
					}
				}
			}
			return(targets);
		}
	}
}
